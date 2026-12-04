using System;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.ServiceModel;
using System.ServiceModel.Security;
using System.Threading.Tasks;

using Torres.TransportTlsSpike.Client;
using Torres.TransportTlsSpike.Contracts;

const string PasswordMarker = "ClaveSecreta-Torres-42";
const string ChatMarker = "MensajeDeChat-Visible-77";

if (args.Length < 4)
{
    Console.WriteLine("Uso: <host> <puerto> <tls|none> <huella|-> [--no-identity] [--relay] [--name <nombre>] [--peer]");
    return 2;
}

string host = args[0];
int port = int.Parse(args[1], CultureInfo.InvariantCulture);
bool usesTls = args[2] == SpikeConstants.TransportModeTls;
string expectedThumbprint = args[3];
bool omitsIdentity = args.Contains("--no-identity");
bool usesRelay = args.Contains("--relay");
bool waitsForPeer = args.Contains("--peer");
int nameIndex = Array.IndexOf(args, "--name");
string userName = nameIndex >= 0 && nameIndex + 1 < args.Length ? args[nameIndex + 1] : "jesus";

Console.WriteLine($"Cliente en {RuntimeInformation.OSDescription} ({RuntimeInformation.RuntimeIdentifier}) → {host}:{port}, modo {args[2]}{(omitsIdentity ? ", sin identidad DNS" : string.Empty)}{(usesRelay ? ", con relevo" : string.Empty)}, usuario {userName}{(waitsForPeer ? ", espera a otro jugador" : string.Empty)}");

using TrafficRelay? relay = usesRelay ? new TrafficRelay(host, port) : null;

var binding = new NetTcpBinding(usesTls ? SecurityMode.Transport : SecurityMode.None);
if (usesTls)
{
    binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.None;
}

binding.OpenTimeout = TimeSpan.FromSeconds(10);
binding.SendTimeout = TimeSpan.FromSeconds(10);

var serviceUri = new Uri($"net.tcp://{host}:{port}{SpikeConstants.ServicePath}");
Uri viaUri = relay is null ? serviceUri : new Uri($"net.tcp://127.0.0.1:{relay.LocalPort}{SpikeConstants.ServicePath}");
EndpointAddress address = omitsIdentity
    ? new EndpointAddress(serviceUri)
    : new EndpointAddress(serviceUri, new DnsEndpointIdentity(SpikeConstants.CertificateIdentity));

var callback = new ChatCallback(userName);
var factory = new DuplexChannelFactory<IChatSession>(new InstanceContext(callback), binding, address);
if (usesTls)
{
    factory.Credentials.ServiceCertificate.SslCertificateAuthentication = new X509ServiceCertificateAuthentication
    {
        CertificateValidationMode = X509CertificateValidationMode.Custom,
        CustomCertificateValidator = expectedThumbprint.EndsWith(".cer", StringComparison.Ordinal) ? CreatePinnedRootValidator(expectedThumbprint) : new ThumbprintValidator(expectedThumbprint),
        RevocationMode = System.Security.Cryptography.X509Certificates.X509RevocationMode.NoCheck,
    };
}

int exitCode;
try
{
    IChatSession session = factory.CreateChannel(address, viaUri);
    string greeting = session.SignIn(userName, PasswordMarker);
    Console.WriteLine($"SignIn respondió: {greeting}");
    bool callbackArrived;
    if (waitsForPeer)
    {
        string ownChat = $"{ChatMarker} desde {RuntimeInformation.OSDescription}";
        DateTime deadline = DateTime.UtcNow.AddSeconds(60);
        while (!callback.FirstPeerChat.IsCompleted && DateTime.UtcNow < deadline)
        {
            session.SendChat(ownChat);
            await Task.WhenAny(callback.FirstPeerChat, Task.Delay(TimeSpan.FromSeconds(1)));
        }

        callbackArrived = callback.FirstPeerChat.IsCompleted;
        if (callbackArrived)
        {
            session.SendChat(ownChat);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }

        Console.WriteLine(callbackArrived ? $"Chat de otro jugador recibido: {callback.FirstPeerChat.Result}" : "No llegó ningún chat de otro jugador en 60 s");
    }
    else
    {
        session.SendChat(ChatMarker);
        Task finished = await Task.WhenAny(callback.FirstChat, Task.Delay(TimeSpan.FromSeconds(5)));
        callbackArrived = finished == callback.FirstChat;
        Console.WriteLine(callbackArrived ? $"Callback dúplex recibido: {callback.FirstChat.Result}" : "Callback dúplex NO llegó");
    }

    ((ICommunicationObject)session).Close();
    factory.Close();
    exitCode = callbackArrived ? 0 : 1;
}
catch (Exception failure)
{
    Console.WriteLine($"FALLO: {failure.GetType().Name}: {failure.Message}");
    if (failure.InnerException is not null)
    {
        Console.WriteLine($"  interna: {failure.InnerException.GetType().Name}: {failure.InnerException.Message}");
    }

    factory.Abort();
    exitCode = 1;
}

if (relay is not null)
{
    await Task.Delay(300);
    Console.WriteLine($"Relevo: {relay.CapturedBytes} bytes capturados; contraseña visible: {(relay.ContainsText(PasswordMarker) ? "SÍ" : "no")}; chat visible: {(relay.ContainsText(ChatMarker) ? "SÍ" : "no")}");
}

Console.WriteLine(exitCode == 0 ? "RESULTADO: OK" : "RESULTADO: FALLÓ");
return exitCode;

static System.IdentityModel.Selectors.X509CertificateValidator CreatePinnedRootValidator(string certificatePath)
{
    var trustedCertificate = System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadCertificateFromFile(certificatePath);
    var chainPolicy = new System.Security.Cryptography.X509Certificates.X509ChainPolicy
    {
        TrustMode = System.Security.Cryptography.X509Certificates.X509ChainTrustMode.CustomRootTrust,
        RevocationMode = System.Security.Cryptography.X509Certificates.X509RevocationMode.NoCheck,
    };
    chainPolicy.CustomTrustStore.Add(trustedCertificate);
    Console.WriteLine("Validador: cadena con raíz propia " + certificatePath);
    return System.IdentityModel.Selectors.X509CertificateValidator.CreateChainTrustValidator(false, chainPolicy);
}
