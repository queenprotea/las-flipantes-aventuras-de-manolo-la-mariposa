using System;
using System.Threading;
using System.Threading.Tasks;

namespace Game.Services
{
    public sealed class MaintenanceSupervisor
    {
        private readonly RoomService _roomService;
        private readonly AvatarUploadRegistry _avatarUploadRegistry;
        private readonly MaintenanceTiming _maintenanceTiming;
        private readonly SessionRegistry _sessionRegistry;
        private readonly KeepAliveTiming _keepAliveTiming;

        private PeriodicTimer? _maintenanceTimer;
        private PeriodicTimer? _keepAliveTimer;
        private Task _maintenanceTask = Task.CompletedTask;
        private Task _keepAliveTask = Task.CompletedTask;
        private TimeSpan _roomInactivityLimit;

        public MaintenanceSupervisor(RoomService roomService, AvatarUploadRegistry avatarUploadRegistry, MaintenanceTiming maintenanceTiming, SessionRegistry sessionRegistry, KeepAliveTiming keepAliveTiming)
        {
            ArgumentNullException.ThrowIfNull(roomService);
            ArgumentNullException.ThrowIfNull(avatarUploadRegistry);
            ArgumentNullException.ThrowIfNull(maintenanceTiming);
            ArgumentNullException.ThrowIfNull(sessionRegistry);
            ArgumentNullException.ThrowIfNull(keepAliveTiming);

            _roomService = roomService;
            _avatarUploadRegistry = avatarUploadRegistry;
            _maintenanceTiming = maintenanceTiming;
            _sessionRegistry = sessionRegistry;
            _keepAliveTiming = keepAliveTiming;
        }

        public void Start(TimeSpan roomInactivityLimit)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(roomInactivityLimit, TimeSpan.Zero);

            _roomInactivityLimit = roomInactivityLimit;
            _maintenanceTimer = new PeriodicTimer(_maintenanceTiming.Period);
            _keepAliveTimer = new PeriodicTimer(_keepAliveTiming.Period);
            _maintenanceTask = Task.Run(MaintainAsync);
            _keepAliveTask = Task.Run(DropSilentSessionsAsync);
        }

        public async Task StopAsync()
        {
            _maintenanceTimer?.Dispose();
            _keepAliveTimer?.Dispose();
            await _maintenanceTask;
            await _keepAliveTask;
        }

        private async Task MaintainAsync()
        {
            while ((_maintenanceTimer is not null) && await _maintenanceTimer.WaitForNextTickAsync())
            {
                _avatarUploadRegistry.DiscardIdle();
                await _roomService.RemoveExpiredMembersAsync(_roomInactivityLimit);
            }
        }

        private async Task DropSilentSessionsAsync()
        {
            while ((_keepAliveTimer is not null) && await _keepAliveTimer.WaitForNextTickAsync())
            {
                _sessionRegistry.DropSilentSessions(_keepAliveTiming.MissesToDrop);
            }
        }
    }
}
