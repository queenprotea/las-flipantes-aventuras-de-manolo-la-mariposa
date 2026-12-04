using System;
using System.IdentityModel.Selectors;
using System.IdentityModel.Tokens;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Torres.TransportTlsSpike.Client
{
    internal sealed class ThumbprintValidator : X509CertificateValidator
    {
        private readonly string _expectedThumbprint;

        internal ThumbprintValidator(string expectedThumbprint)
        {
            _expectedThumbprint = expectedThumbprint;
        }

        public override void Validate(X509Certificate2 certificate)
        {
            string receivedThumbprint = certificate.GetCertHashString(HashAlgorithmName.SHA256);
            Console.WriteLine($"Validador: huella recibida {receivedThumbprint}");
            if (!string.Equals(receivedThumbprint, _expectedThumbprint, StringComparison.OrdinalIgnoreCase))
            {
                throw new SecurityTokenValidationException("La huella del certificado no coincide");
            }
        }
    }
}
