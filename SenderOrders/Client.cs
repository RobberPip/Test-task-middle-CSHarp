using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Google.Protobuf.WellKnownTypes;
using Grpc.Net.Client;
using Grpc.Net.Client.Web;
using SenderOrders.Entity;
using Sms.Test;

namespace SenderOrders;
public sealed class SmsRemoteException : Exception
{
    public SmsRemoteException(string message) : base(message) { }
}
public static class SmsClientFactory
{
    public static ISmsClient CreateHttp(string endpoint, string username, string password, HttpMessageHandler? handler = null)
        => new SmsHttpClient(endpoint, username, password, handler);

    public static ISmsClient CreateGrpc(string grpcAddress, GrpcChannelOptions? options = null)
        => new SmsGrpcClient(grpcAddress, options);
}

#region HTTP (Часть 1)
public  sealed class SmsHttpClient : ISmsClient, IDisposable
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _json;

    public SmsHttpClient(string endpoint, string username, string password, HttpMessageHandler? handler = null)
    {
        if (string.IsNullOrWhiteSpace(endpoint)) throw new ArgumentNullException(nameof(endpoint));

        _http = handler is null ? new HttpClient() : new HttpClient(handler, disposeHandler: false);
        _http.BaseAddress = new Uri(endpoint);
        var token = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}"));
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", token);
        _json = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
    }
    public async Task<IReadOnlyList<Dish>> GetMenuAsync(bool withPrice = true, CancellationToken ct = default)
    {
        var body = new
        {
            Command = "GetMenu",
            CommandParameters = new { WithPrice = withPrice }
        };

        using var content = new StringContent(JsonSerializer.Serialize(body, _json), Encoding.UTF8, "application/json");
        using var resp = await _http.PostAsync("", content, ct).ConfigureAwait(false);
        var json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        var parsed = JsonSerializer.Deserialize<HttpGetMenuResponse>(json, _json)
                     ?? throw new InvalidOperationException("Empty response.");

        if (!parsed.Success)
            throw new SmsRemoteException(parsed.ErrorMessage ?? "Server returned Success=false.");
        var dishes = parsed.Data?.MenuItems?.Select(m => new Dish(
            m.Id ?? "",
            m.Article ?? "",
            m.Name ?? "",
            Convert.ToDecimal(m.Price),
            m.IsWeighted,
            m.FullPath,
            (List<string>)(m.Barcodes ?? new List<string>())
        )).ToArray() ?? Array.Empty<Dish>();

        return dishes;
    }
    public async Task SendOrderAsync(OrderDto order, CancellationToken ct = default)
    {
        var body = new
        {
            Command = "SendOrder",
            CommandParameters = new
            {
                OrderId = order.Id,
                MenuItems = order.Items.Select(i => new { Id = i.Id, Quantity = i.Quantity.ToString(System.Globalization.CultureInfo.InvariantCulture) })
            }
        };

        using var content = new StringContent(JsonSerializer.Serialize(body, _json), Encoding.UTF8, "application/json");
        using var resp = await _http.PostAsync("", content, ct).ConfigureAwait(false);
        var json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        var parsed = JsonSerializer.Deserialize<HttpBaseResponse>(json, _json)
                     ?? throw new InvalidOperationException("Empty response.");
        if (!parsed.Success)
            throw new SmsRemoteException(parsed.ErrorMessage ?? "Server returned Success=false.");
    }

    public void Dispose() => _http.Dispose();
}
#endregion

#region gRPC (Часть 2)

    public sealed class SmsGrpcClient : ISmsClient
    {
        private readonly SmsTestService.SmsTestServiceClient _client;

        public SmsGrpcClient(string grpcAddress, GrpcChannelOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(grpcAddress))
                throw new ArgumentNullException(nameof(grpcAddress));

            AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

            var httpHandler = new HttpClientHandler
            {
                // ВНИМАНИЕ: отключаем проверку сертификата
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            };

            var channel = GrpcChannel.ForAddress(grpcAddress, new GrpcChannelOptions
            {
                HttpHandler = httpHandler
            });

            _client = new SmsTestService.SmsTestServiceClient(channel);
        }


        public async Task<IReadOnlyList<Dish>> GetMenuAsync(bool withPrice = true, CancellationToken ct = default)
        {
            var resp = await _client.GetMenuAsync(new BoolValue { Value = withPrice }, cancellationToken: ct).ConfigureAwait(false);
            
            if (!resp.Success)
                throw new SmsRemoteException(resp.ErrorMessage ?? "Server returned Success=false.");

            var dishes = resp.MenuItems.Select(m => new Dish(
                m.Id ?? "",
                m.Article ?? "",
                m.Name ?? "",
                Convert.ToDecimal(m.Price),
                m.IsWeighted,
                m.FullPath,
                m.Barcodes != null ? m.Barcodes.ToList() : new List<string>()
            )).ToArray();

            return dishes;
        }

        public async Task SendOrderAsync(OrderDto order, CancellationToken ct = default)
        {
            var grpcOrder = new Sms.Test.Order { Id = order.Id };
            grpcOrder.OrderItems.AddRange(order.Items.Select(i => new Sms.Test.OrderItem
            {
                Id = i.Id,
                Quantity = (double)i.Quantity
            }));

            var resp = await _client.SendOrderAsync(grpcOrder, cancellationToken: ct).ConfigureAwait(false);

            if (!resp.Success)
                throw new SmsRemoteException(resp.ErrorMessage ?? "Server returned Success=false.");
        }
    }

    #endregion
