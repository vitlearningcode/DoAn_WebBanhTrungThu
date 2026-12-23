using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace WebBanhTrungThu.Hubs
{
    [Authorize(Policy = "ChinhSachTacNghiepBanHang")]
    public class PosRealtimeHub : Hub
    {
    }
}
