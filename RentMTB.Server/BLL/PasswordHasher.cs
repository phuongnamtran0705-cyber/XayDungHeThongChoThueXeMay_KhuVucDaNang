using System.Security.Cryptography;
namespace RentMTB.Server.BLL;
public static class PasswordHasher {
 const int Iterations=600000;
 public static string Hash(string password) {
  var salt=RandomNumberGenerator.GetBytes(16);
  var hash=Rfc2898DeriveBytes.Pbkdf2(password,salt,Iterations,HashAlgorithmName.SHA256,32);
  return $"pbkdf2${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
 }
 public static bool Verify(string password,string stored) {
  try {var p=stored.Split('$'); if(p.Length!=4 || p[0]!="pbkdf2" || p[1]!=Iterations.ToString()) return false;
   var salt=Convert.FromBase64String(p[2]); var expected=Convert.FromBase64String(p[3]);
   return salt.Length==16 && expected.Length==32 && CryptographicOperations.FixedTimeEquals(expected,Rfc2898DeriveBytes.Pbkdf2(password,salt,Iterations,HashAlgorithmName.SHA256,32));
  } catch(FormatException){return false;}
 }
}
