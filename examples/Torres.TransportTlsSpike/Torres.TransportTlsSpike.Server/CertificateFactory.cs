using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using Torres.TransportTlsSpike.Contracts;

namespace Torres.TransportTlsSpike.Server
{
    internal static class CertificateFactory
    {
        private const int KeySizeBits = 2048;
        private const int ValidYears = 2;
        private const string ServerAuthenticationOid = "1.3.6.1.5.5.7.3.1";

        internal static void Generate(string pfxPath, string password)
        {
            using RSA keyPair = RSA.Create(KeySizeBits);
            var request = new CertificateRequest($"CN={SpikeConstants.CertificateIdentity}", keyPair, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var alternativeNames = new SubjectAlternativeNameBuilder();
            alternativeNames.AddDnsName(SpikeConstants.CertificateIdentity);
            request.CertificateExtensions.Add(alternativeNames.Build());
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new Oid(ServerAuthenticationOid) }, false));
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
            DateTimeOffset now = DateTimeOffset.UtcNow;
            using X509Certificate2 certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddYears(ValidYears));
            File.WriteAllBytes(pfxPath, certificate.Export(X509ContentType.Pfx, password));
            Console.WriteLine($"Certificado escrito en {pfxPath}");
            Console.WriteLine($"Huella SHA-256: {certificate.GetCertHashString(HashAlgorithmName.SHA256)}");
        }

        internal static X509Certificate2 Load(string pfxPath, string password)
        {
            X509Certificate2 certificate = X509CertificateLoader.LoadPkcs12FromFile(pfxPath, password);

            return certificate;
        }
    }
}
