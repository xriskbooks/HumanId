# Architecture & Mathematical Guarantees

## 1. Bijective Modular Multiplication

In modular arithmetic modulo $2^k$, multiplication by an integer $M$ is a bijection (one-to-one and onto) on $\{0, 1, \dots, 2^k - 1\}$ if and only if $\gcd(M, 2^k) = 1$—that is, **$M$ is odd**.

During construction, `IdCodeEncoder` hashes the UTF-8 seed bytes with `XxHash64` using two distinct seeds to generate $h_1$ and $h_2$, then sets the least significant bit of every multiplier to `1` (`| 1`).

Each encoding call performs a two-round affine-XOR permutation within the target bit mask:

$$x_1 = ((x_0 \cdot M_{\text{seed}}) \oplus K_{\text{seed}}) \bmod 2^k$$
$$x_2 = ((x_1 \cdot M_{\text{fixed}}) \oplus (K_{\text{seed}} \gg s)) \bmod 2^k$$

Because multiplication by an odd constant modulo $2^k$, bitwise XOR, and right-shifted constant XOR are all bijections on $k$-bit integers, their composition is strictly collision-free across the entire input domain.

## 2. Decoding

Every step above can be undone exactly, so decoding runs the rounds backwards:

$$x_1 = ((x_2 \oplus (K_{\text{seed}} \gg s)) \cdot M_{\text{fixed}}^{-1}) \bmod 2^k$$
$$x_0 = ((x_1 \oplus K_{\text{seed}}) \cdot M_{\text{seed}}^{-1}) \bmod 2^k$$

The inverse $M^{-1}$ of an odd $M$ modulo $2^k$ is found once, at construction, by Newton's iteration $y \leftarrow y(2 - My)$ starting from $y = M$: each step doubles the number of correct low bits (3, 6, 12, 24, 48, 96). An inverse modulo $2^{32}$ or $2^{64}$ is also an inverse modulo every smaller power of two, so one inverse serves the 16-, 31- and 32-bit widths of the same multiplier.

Before unscrambling, the decoder strips and checks the prefix, reads the body as a base-26 or base-20 number, and rejects any value of $2^k$ or more. Because the code length is fixed and every value below $2^k$ has exactly one code, each accepted code re-encodes to itself (apart from letter case).

## 3. Check Letter

When `CheckLetter` is on, the encoder appends one letter computed with Verhoeff's method. The  of the alphabet ( = 26 or  profanity-safe) are numbered -e \dots N-1 treated as the elements of the dihedral group  order  
- number  < N/2 the rotation ^k and number  \ge N/2 the reflection  r^{k - N/2}1 For body digits  \dots d_{L-1} check digit  chosen so that

$$\sigma^{L}(d_0) \cdot \sigma^{L-1}(d_1) \cdots \sigma(d_{L-1}) \cdot c = e$$

where sigma a fixed permutation of the group with sigma(u) \cdot v \ne \sigma(v) \cdot u all  \ne v1

- **A single wrong letter** changes one factor of the product. Group cancellation means the product can no longer equal 1
- **Two neighbouring letters swapped** turn sigma(u) \cdot v sigma(v) \cdot u197121after applying the same power of sigma both), which differ by the property of sigma1 This includes a swap of the last body letter with the check letter.

A plain weighted sum modulo 26 cannot do both, because 26 is not prime: any weight that catches every wrong letter is odd, and the difference of two odd weights is even, so swaps of letters 13 apart (such as `A` and `N`) slip through. That is why the non-abelian dihedral group is used. The permutations for   found by a backtracking search. The tests check the property of sigma every pair, and verify on every 16-bit code that each single wrong letter and each neighbour swap is rejected.

## 4. Alphabet Sizing & Capacity

| Bit Width ($k$) | Domain Size ($2^k$) | Base-26 Length ($26^L \ge 2^k$) | Base-20 Length ($20^L \ge 2^k$) |
| :--- | :--- | :--- | :--- |
| 16 | $6.55 \times 10^4$ | $4$ ($4.56 \times 10^5$) | $4$ ($1.60 \times 10^5$) |
| 31 | $2.15 \times 10^9$ | $7$ ($8.03 \times 10^9$) | $8$ ($2.56 \times 10^{10}$) |
| 32 | $4.29 \times 10^9$ | $7$ ($8.03 \times 10^9$) | $8$ ($2.56 \times 10^{10}$) |
| 63 | $9.22 \times 10^{18}$ | $14$ ($6.45 \times 10^{19}$) | $15$ ($3.28 \times 10^{19}$) |
| 64 | $1.84 \times 10^{19}$ | $14$ ($6.45 \times 10^{19}$) | $15$ ($3.28 \times 10^{19}$) |

## 5. Single-Allocation Memory Layout

`FormatCode` allocates the exact final string buffer once via `string.Create`, copying the optional prefix and separator into the leading slice and writing base-$B$ digits right-to-left into the trailing slice. The check letter, when on, is computed from the written body letters and stored in the final slot. Only the returned `string` object is allocated on the managed heap.
