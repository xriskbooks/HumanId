using Microsoft.Extensions.DependencyInjection;
using HumanId;

var services = new ServiceCollection();

services.AddKeyedIdCodeEncoder("Users", seed: "Users-v1", prefix: "USR");
services.AddKeyedIdCodeEncoder("Orders", options =>
{
    options.Seed = "Orders-v1";
    options.Prefix = "ORD";
    options.Separator = "-";
});
services.AddKeyedIdCodeEncoder("Coupons", seed: "Coupons-v1");

using var provider = services.BuildServiceProvider();

// Resolve via Keyed DI or IIdCodeEncoderFactory
var userEncoder = provider.GetRequiredKeyedService<IdCodeEncoder>("Users");
var factory = provider.GetRequiredService<IIdCodeEncoderFactory>();
var orderEncoder = factory.GetEncoder("Orders");
var couponEncoder = factory.GetEncoder("Coupons");

Console.WriteLine("=== HumanId (.NET 11 / C# 15) Demo ===\n");

Console.WriteLine("1. Sequential DB IDs (31-bit int):");
for (int id = 1; id <= 3; id++)
{
    Console.WriteLine($"   ID {id} -> User: {userEncoder.Encode31(id)} | Order: {orderEncoder.Encode31(id)}");
}

Console.WriteLine("\n2. Profanity-Safe Mode (Base-20, No Vowels/Y):");
Console.WriteLine($"   User 1042 (Safe):  {userEncoder.Encode31(1042, profanitySafe: true)}");
Console.WriteLine($"   Order 1042 (Safe): {orderEncoder.Encode31(1042, profanitySafe: true)}");

Console.WriteLine("\n3. 16-bit Short Codes & 63-bit Long Codes:");
Console.WriteLine($"   16-bit Coupon (42):          {couponEncoder.Encode16(42, profanitySafe: true)}");
Console.WriteLine($"   63-bit Order (98765432100):  {orderEncoder.Encode63(98_765_432_100L)}");
Console.WriteLine($"   64-bit Max (ulong.MaxValue): {orderEncoder.Encode64(ulong.MaxValue, profanitySafe: true)}");

Console.WriteLine("\n4. Decoding (codes back to IDs):");
string userCode = userEncoder.Encode31(1042, profanitySafe: true);
Console.WriteLine($"   {userCode} -> User ID {userEncoder.Decode31(userCode, profanitySafe: true)}");
Console.WriteLine($"   {userCode.ToLowerInvariant()} (typed in lower case) -> User ID {userEncoder.Decode31(userCode.ToLowerInvariant(), profanitySafe: true)}");
Console.WriteLine($"   {userCode} with the Orders encoder -> accepted: {orderEncoder.TryDecode31(userCode, out _, profanitySafe: true)}");

Console.WriteLine("\n5. Typos caught by the check letter (16-bit: 4 letters + 1 check letter):");
var documentEncoder = new IdCodeEncoder("Documents-v1");
string documentCode = documentEncoder.Encode16(7);
char[] wrongLetter = documentCode.ToCharArray();
wrongLetter[1] = wrongLetter[1] == 'Q' ? 'R' : 'Q';
char[] swapped = documentCode.ToCharArray();
(swapped[1], swapped[2]) = (swapped[2], swapped[1]);
Console.WriteLine($"   Document 7 -> {documentCode} -> back to {documentEncoder.Decode16(documentCode)}");
Console.WriteLine($"   {new string(wrongLetter)} (one wrong letter) -> accepted: {documentEncoder.TryDecode16(new string(wrongLetter), out _)}");
Console.WriteLine($"   {new string(swapped)} (two letters swapped) -> accepted: {documentEncoder.TryDecode16(new string(swapped), out _)}");
