using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

using CoreWCF;
using CoreWCF.Configuration;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging;

using Torres.TransportTlsSpike.Contracts;
using Torres.TransportTlsSpike.Server;

if (args.Length >= 3 && args[0] == "generate")
{
    CertificateFactory.Generate(args[1], args[2]);
    return 0;
}

if (args.Length < 3 || args[0] != "serve")
{
    Console.WriteLine("Uso: generate <pfx> <contraseña> | serve <puerto> <tls|none> [pfx contraseña]");
    return 2;
}

int port = int.Parse(args[1], CultureInfo.InvariantCulture);
bool usesTls = args[2] == SpikeConstants.TransportModeTls;
X509Certificate2? serviceCertificate = usesTls ? CertificateFactory.Load(args[3], args[4]) : null;

WebApplicationBuilder builder = WebApplication.CreateBuilder();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.WebHost.UseNetTcp(port);
builder.Services.AddServiceModelServices();

WebApplication app = builder.Build();
app.UseServiceModel(serviceBuilder =>
{
    var binding = new NetTcpBinding(usesTls ? SecurityMode.Transport : SecurityMode.None);
    if (usesTls)
    {
        binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.None;
    }

    serviceBuilder.AddService<ChatService>();
    serviceBuilder.AddServiceEndpoint<ChatService, IChatSession>(binding, SpikeConstants.ServicePath);
    if (serviceCertificate is not null)
    {
        serviceBuilder.ConfigureServiceHostBase<ChatService>(host => host.Credentials.ServiceCertificate.Certificate = serviceCertificate);
    }
});

Console.WriteLine($"Servidor en {RuntimeInformation.OSDescription} ({RuntimeInformation.RuntimeIdentifier}), puerto {port}, modo {args[2]}");
if (serviceCertificate is not null)
{
    Console.WriteLine($"Certificado: {serviceCertificate.Subject}, huella SHA-256 {serviceCertificate.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256)}");
}

app.Run();
return 0;
