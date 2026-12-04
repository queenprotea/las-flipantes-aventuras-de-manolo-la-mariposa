using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

const string CertificateName = "torres-server";
const string PrivateFileName = "torres-server.pfx";
const string PublicFileName = "torres-server.cer";
const string ServerAuthenticationOid = "1.3.6.1.5.5.7.3.1";
const int KeySizeBits = 3072;
const int ValidYears = 5;
const int ExpectedArgumentCount = 2;
const int UsageExitCode = 2;
const string UsageMessage = "Uso: dotnet run tools/generar-certificado.cs -- <carpeta de salida> <contraseña del .pfx>";

if (args.Length != ExpectedArgumentCount)
{
    Console.WriteLine(UsageMessage);
    return UsageExitCode;
}

string outputFolder = Path.GetFullPath(args[0]);
string pfxPassword = args[1];
Directory.CreateDirectory(outputFolder);

using RSA keyPair = RSA.Create(KeySizeBits);
var request = new CertificateRequest($"CN={CertificateName}", keyPair, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
var alternativeNames = new SubjectAlternativeNameBuilder();
alternativeNames.AddDnsName(CertificateName);
request.CertificateExtensions.Add(alternativeNames.Build());
request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new Oid(ServerAuthenticationOid) }, false));
request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));

DateTimeOffset createdAt = DateTimeOffset.UtcNow;
using X509Certificate2 certificate = request.CreateSelfSigned(createdAt.AddDays(-1), createdAt.AddYears(ValidYears));
string privatePath = Path.Combine(outputFolder, PrivateFileName);
string publicPath = Path.Combine(outputFolder, PublicFileName);
File.WriteAllBytes(privatePath, certificate.Export(X509ContentType.Pkcs12, pfxPassword));
File.WriteAllBytes(publicPath, certificate.Export(X509ContentType.Cert));

Console.WriteLine($"Certificado privado del servidor (no se sube al repositorio): {privatePath}");
Console.WriteLine($"Certificado público para los clientes: {publicPath}");
Console.WriteLine($"Huella SHA-256: {certificate.GetCertHashString(HashAlgorithmName.SHA256)}");
Console.WriteLine($"Válido hasta: {certificate.NotAfter:yyyy-MM-dd}");
return 0;
