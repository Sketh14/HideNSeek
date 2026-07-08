#define ENABLE_INFO_PRINT

using Godot;
using System;
using System.Net;
using System.Net.Sockets;

using System.Threading;
using System.Threading.Tasks;

using static HideNSeek.UniversalConstantCS;

namespace HideNSeek
{
    public partial class LobbyManagerCS : Node
    {
        [Export] private Button _startBt { get; set; }

        private UdpClient _udpClient;
        private IPEndPoint _remoteEP;

        private bool _running;
        private GameState _gameState;
        private double _currStateTime = 0.0;

        private CancellationTokenSource _cts;

        ~LobbyManagerCS()
        {
            Shutdown();
        }

        LobbyManagerCS()
        {
            _udpClient = new UdpClient(0);
            // _remoteEP = new IPEndPoint(IPAddress.Any, GOOGLE_CLOUD_PORT);
            _remoteEP = new IPEndPoint(IPAddress.Parse("35.209.11.97"), GOOGLE_CLOUD_PORT);

            _cts = new CancellationTokenSource();
        }

        public void Shutdown()
        {
            _running = false;
            _cts?.Cancel();
        }

        public override void _Ready()
        {
            _running = false;
            _gameState = GameState.NOT_STARTED;

            _startBt.Pressed += CreateLobby;
        }

        public void CreateLobby()
        {
            GD.Print("CreateLobby requested");
            _running = true;
            _gameState = GameState.LOBBY_CREATION;

            Task.Run(() => HandleNetwork(_cts.Token), _cts.Token);
        }

        // Called every frame. 'delta' is the elapsed time since the previous frame.
        public override void _Process(double delta)
        {
            if (!_running) return;

            switch (_gameState)
            {
                case GameState.LOBBY_CREATION:
                    SendLobbyCreationRequest(delta);

                    break;

                case GameState.LOBBY_CHECK:
                    SendLobbyCheckRequest(delta);

                    break;

                case GameState.LOBBY_JOINED:
                    SendLobbyPing(delta);

                    break;
            }
        }

        private void SendLobbyCreationRequest(double delta)
        {
            _currStateTime += delta;
            if (_currStateTime < LOBBY_CREATION_RQST_INTERVAL) return;

            _currStateTime = 0;

            SystemPacketCS lobCrePacket = new SystemPacketCS(SubPacketType.LOBBY_CREATION, 0, null);
            byte[] msgData = lobCrePacket.GetBytes();
            _udpClient.Send(msgData, msgData.Length, _remoteEP);

#if ENABLE_INFO_PRINT
            GD.Print($"-- SendLobbyCreationRequest | {lobCrePacket.TimeStamp} --");
#endif
        }

        private void SendLobbyCheckRequest(double delta)
        {
            _currStateTime += delta;
            if (_currStateTime < LOBBY_CHECK_INTERVAL) return;

            _currStateTime = 0;

            SystemPacketCS lobCrePacket = new SystemPacketCS(SubPacketType.LOBBY_CHECK, 0);
            byte[] msgData = lobCrePacket.GetBytes();
            _udpClient.Send(msgData, msgData.Length, _remoteEP);

#if ENABLE_INFO_PRINT
            GD.Print($"-- SendLobbyCheckRequest | {lobCrePacket.TimeStamp} --");
#endif
        }

        private void SendLobbyPing(double delta)
        {
            _currStateTime += delta;
            if (_currStateTime < LOBBY_PING_INTERVAL) return;

            _currStateTime = 0;

            SystemPacketCS lobPingPacket = new SystemPacketCS(SubPacketType.LOBBY_PING, 0);
            byte[] msgData = lobPingPacket.GetBytes();
            _udpClient.Send(msgData, msgData.Length, _remoteEP);

#if ENABLE_INFO_PRINT
            GD.Print($"-- SendLobbyPing | {lobPingPacket.TimeStamp} --");
#endif
        }

        private async Task HandleNetwork(CancellationToken cancelToken)
        {
            while (_running)
            {
                if (_udpClient.Available > 0)
                {
                    UdpReceiveResult udpResult = await _udpClient.ReceiveAsync();
                    byte[] msgBuffer = udpResult.Buffer;

                    SystemPacketCS sysPac = new SystemPacketCS(msgBuffer);

                    if (sysPac.IsAck != 1) continue;

                    switch (sysPac.SubPacketType)
                    {
                        case SubPacketType.LOBBY_CREATION:
                            _gameState = GameState.LOBBY_JOINED;
                            _currStateTime = 0;

                            break;

                        case SubPacketType.LOBBY_CHECK:
                            Span<byte> ipAddress = sysPac.Payload!.AsSpan(0, UINT32_SIZE);
#if ENABLE_INFO_PRINT
                            // GD.Print(string.Join(",", sysPac.Payload!));
                            GD.Print($"Lobby IP: {new IPAddress(ipAddress)}" + $" | Port: {BitConverter.ToUInt32(sysPac.Payload!, UINT32_SIZE)}");
#endif

                            break;

                        case SubPacketType.LOBBY_PING:
#if ENABLE_INFO_PRINT
                            GD.Print($"-- Received LobbyPing | {DateTime.Now.Ticks} --");
#endif

                            break;
                    }
                }

                await Task.Delay(NETWORK_INTERVAL, cancelToken);
            }
        }
    }
}