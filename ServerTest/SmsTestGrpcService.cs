using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Sms.Test;

namespace ServerTest;

public class SmsTestGrpcService : SmsTestService.SmsTestServiceBase
{
    public override Task<GetMenuResponse> GetMenu(BoolValue request, ServerCallContext context)
    {
        var response = new GetMenuResponse
        {
            Success = true,
            ErrorMessage = ""
        };

        response.MenuItems.Add(new MenuItem
        {
            Id = "1",
            Name = "Пельмени",
            Article = "A1",
            Price = 250,
            IsWeighted = false
        });

        response.MenuItems.Add(new MenuItem
        {
            Id = "2",
            Name = "Борщ",
            Article = "A2",
            Price = 150,
            IsWeighted = false
        });

        return Task.FromResult(response);
    }

    public override Task<SendOrderResponse> SendOrder(Order request, ServerCallContext context)
    {
        return Task.FromResult(new SendOrderResponse
        {
            Success = true,
            ErrorMessage = ""
        });
    }
}