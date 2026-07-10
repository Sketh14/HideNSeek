// This will be only for the Lobby

#define ENABLE_INFO_PRINT

#define DEBUG_HANDLE_MESSAGE_PRINT
// #define DEBUG_NETWORK_PRINT

#define TEST_FILL_CLIENT_LIST

using Godot;
using System;

using System.Collections.Concurrent;
using System.Collections.Generic;

using System.Net;
using System.Net.Sockets;

using System.Threading;
using System.Threading.Tasks;

using static HideNSeek.UniversalConstantCS;

namespace HideNSeek
{
    public partial class LobbyManagerCS : Node
    {
        [Export] private Button _hostBt { get; set; }
        [Export] private Button _joinBt { get; set; }
        [Export] private Button _startBt { get; set; }
        [Export] private LineEdit _userNameLineEdit { get; set; }

        [Signal] public delegate void OnGameStatusChangeEventHandler();

        private UdpClient _udpClient;
        private IPEndPoint _remoteEP, _lobbyDiscoveryEP;

        private bool _running, _clientAwaiting, _isHost;
        private GameState _gameState;
        private double _currStateTime, _currPingTime;

        private string _userName;
        private Int64 _userId;

        private List<ClientInfo> _clientInfoList;
        private GameSessionAutoload _currGameSession;

        private ConcurrentQueue<NetworkMessageCS> _incomingNMQueue;
        private ConcurrentQueue<NetworkMessageCS> _outgoingNMQueue;

        private Random _currRandom;
        private CancellationTokenSource _cts;

        ~LobbyManagerCS()
        {
            Shutdown();
        }

        LobbyManagerCS()
        {
            _udpClient = new UdpClient(0);

            _remoteEP = new IPEndPoint(IPAddress.Loopback, 0);
            _lobbyDiscoveryEP = new IPEndPoint(IPAddress.Loopback, GOOGLE_CLOUD_PORT);
            // _lobbyDiscoveryEP = new IPEndPoint(IPAddress.Parse("35.209.11.97"), GOOGLE_CLOUD_PORT);

            _incomingNMQueue = new ConcurrentQueue<NetworkMessageCS>();
            _outgoingNMQueue = new ConcurrentQueue<NetworkMessageCS>();
            _clientInfoList = new List<ClientInfo>();

            _currPingTime = _currStateTime = 0.0;

            _userId = -1;
            _userName = TEST_USERNAME_CLIENT1;

            _currRandom = new Random();
            _cts = new CancellationTokenSource();
        }

        public void Shutdown()
        {
            _running = false;
            _cts?.Cancel();
            _udpClient.Close();
        }

        public override void _ExitTree()
        {
            _startBt.Pressed -= StartGame;

            base._ExitTree();
        }

        public override void _Ready()
        {
            _running = false;
            _gameState = GameState.NOT_STARTED;

            _currGameSession = GetNode<GameSessionAutoload>("/root/GameSessionAutoload");
            _currGameSession.SelfUDPClient = _udpClient;

            _userNameLineEdit.Text = TEST_USERNAME_CLIENT1;

            _hostBt.Pressed += () => InitializeManager(hostLobby: true);
            _joinBt.Pressed += () => InitializeManager(hostLobby: false);

            _startBt.Pressed += StartGame;

#if TEST_FILL_CLIENT_LIST
            _clientInfoList.Add(new ClientInfo()
            {
                ClientEP = new IPEndPoint(IPAddress.Loopback, 31851)
            });
#endif
        }

        private void StartGame()
        {
            GD.Print("-- StartGame requested --");

            SystemPacketCS sysPacTemp = new SystemPacketCS(SubPacketType.START_GAME, 0);

            byte[] sysPacBytes = sysPacTemp.GetBytes();
            NetworkMessageCS nmTemp = new NetworkMessageCS(_remoteEP, sysPacBytes, DateTime.Now);
            _outgoingNMQueue.Enqueue(nmTemp);

            _currGameSession.ClientInfoList = _clientInfoList;

            _gameState = GameState.STARTED;

            EmitSignal(SignalName.OnGameStatusChange);
        }

        public void InitializeManager(bool hostLobby = true)
        {
            GD.Print("-- InitializeManager requested --");

            _isHost = hostLobby;
            _currGameSession.IsHost = hostLobby;
            _running = true;
            _userName = _userNameLineEdit.Text;
            GD.Print($"User Name: {_userName}");

            if (hostLobby)
            {
                _userId = 1;
                _gameState = GameState.LOBBY_CREATION;
            }
            else
            {
                _gameState = GameState.LOBBY_CHECK;
            }

            Task.Run(() => HandleNetwork(_cts.Token), _cts.Token);
        }

        // Called every frame. 'delta' is the elapsed time since the previous frame.
        public override void _Process(double delta)
        {
            if (!_running) return;

            HandleMessages();
            switch (_gameState)
            {
                case GameState.LOBBY_CREATION:
                    SendLobbyCreationRequest(delta);

                    break;

                case GameState.LOBBY_CREATED:
                    SendLobbyPing(delta);

                    // Hole Punch to client
                    if (_clientAwaiting)
                        SendLobbyHolePunchRequest(delta);

                    break;

                case GameState.LOBBY_CHECK:
                    SendLobbyCheckRequest(delta);

                    break;

                case GameState.LOBBY_JOINED:
                    SendLobbyPing(delta);

                    break;

                case GameState.CONNECTING:
                    SendLobbyHolePunchRequest(delta);

                    break;

                case GameState.STARTED:
                    if (_isHost) break;

                    SendPing(delta);

                    break;
            }
        }

        #region LobbyCreator

        private void SendLobbyCreationRequest(double delta)
        {
            _currStateTime += delta;
            if (_currStateTime < LOBBY_CREATION_RQST_INTERVAL) return;

            _currStateTime = 0;

            SystemPacketCS lobCrePacket = new SystemPacketCS(SubPacketType.LOBBY_CREATION, 0, null);
            byte[] msgData = lobCrePacket.GetBytes();
            _udpClient.Send(msgData, msgData.Length, _lobbyDiscoveryEP);

#if ENABLE_INFO_PRINT
            GD.Print($"-- SendLobbyCreationRequest | {lobCrePacket.TimeStamp} --");
#endif
        }

        private void SendLobbyPing(double delta)
        {
            _currStateTime += delta;
            if (_currStateTime < LOBBY_PING_INTERVAL) return;

            _currStateTime = 0;

            SystemPacketCS lobPingPacket = new SystemPacketCS(SubPacketType.LOBBY_PING, 0);
            byte[] msgData = lobPingPacket.GetBytes();
            _udpClient.Send(msgData, msgData.Length, _lobbyDiscoveryEP);

#if ENABLE_INFO_PRINT
            GD.Print($"-- SendLobbyPing | {lobPingPacket.TimeStamp} --");
#endif
        }

        #endregion LobbyCreator

        #region LobbyJoiner

        private void SendLobbyCheckRequest(double delta)
        {
            _currStateTime += delta;
            if (_currStateTime < LOBBY_CHECK_INTERVAL) return;

            _currStateTime = 0;

            SystemPacketCS lobCrePacket = new SystemPacketCS(SubPacketType.LOBBY_CHECK, 0);
            byte[] msgData = lobCrePacket.GetBytes();
            _udpClient.Send(msgData, msgData.Length, _lobbyDiscoveryEP);

#if ENABLE_INFO_PRINT
            GD.Print($"-- SendLobbyCheckRequest | {lobCrePacket.TimeStamp} --");
#endif
        }

        private void SendPing(double delta)
        {
            _currPingTime += delta;

            if (_currPingTime < LOBBY_PING_INTERVAL) return;
            _currPingTime = 0;

            SystemPacketCS packetData = new SystemPacketCS(SubPacketType.PING, 0, null, _userId);
            // packetData.Payload = BitConverter.GetBytes(_userId);

            NetworkMessageCS nm = new NetworkMessageCS(_remoteEP, packetData, DateTime.Now);
            _outgoingNMQueue.Enqueue(nm);

#if DEBUG_RQST_PRINT
			GD.Print($"-- Enqueue Ping | {packetData.TimeStamp} --");
#endif
        }

        #endregion LobbyJoiner

        #region CommonRequest

        private void SendLobbyHolePunchRequest(double delta)
        {
            _currStateTime += delta;

            if (_currStateTime < LOBBY_HOLE_PUNCH_INTERVAL) return;
            _currStateTime = 0;

            SystemPacketCS lobCrePacket = new SystemPacketCS(SubPacketType.CONNECT, 0, _userName);

            NetworkMessageCS nm = new NetworkMessageCS(_remoteEP, lobCrePacket, DateTime.Now);
            _outgoingNMQueue.Enqueue(nm);

#if DEBUG_CONNECT_PRINT
			GD.Print($"-- SendLobbyHolePunchRequest | {lobCrePacket.TimeStamp} --");
#endif
        }

        #endregion CommonRequest

        private void HandleMessages()
        {
            NetworkMessageCS nm;
            bool haveMsg = _incomingNMQueue.TryDequeue(out nm);

            if (haveMsg)
            {
                switch (nm!.PacketData!.PacketType)
                {
                    case PacketType.SYSTEM:
                        SystemPacketCS sysPac;
                        switch (nm!.PacketData!.SubPacketType)
                        {
                            // Send the ping-ack back
                            case SubPacketType.PING:
                                {
                                    if (nm!.PacketData!.IsAck == 1)
                                    {
#if DEBUG_HANDLE_MESSAGE_PRINT
                                        GD.Print($"PING Ack Received | {nm!.PacketData!.TimeStamp}\n");
#endif
                                        break;
                                    }

                                    sysPac = nm!.PacketData! as SystemPacketCS;

#if DEBUG_HANDLE_MESSAGE_PRINT
                                    GD.Print($"Received Ping | {nm!.PacketData!.TimeStamp} | Id: {sysPac?.UserID ?? 0}");
#endif
                                    nm!.PacketData!.IsAck = 1;
                                    nm!.PacketData!.Payload = null;
                                    nm!.PacketData!.TimeStamp = DateTime.Now.Ticks;

                                    _outgoingNMQueue.Enqueue(nm);
                                }
                                break;

                            case SubPacketType.CONNECT:
                                {
                                    if (nm!.PacketData!.IsAck == 1)
                                    {
#if DEBUG_HANDLE_MESSAGE_PRINT
                                        GD.Print($"CONNECT Ack Received | {nm!.PacketData!.TimeStamp}\n");
#endif
                                        if (_isHost)
                                        {
                                            _clientAwaiting = false;

                                            //TODO: Once Ack is received from the client, it is confirmed that the client exists, so add to the list
                                            int i = 0;
                                            for (; i < _clientInfoList.Count; i++)
                                            {
                                                if (_clientInfoList[i].ClientEP.Equals(nm!.SenderEP))
                                                    _clientInfoList[i].lastTimestamp = DateTime.Now.Ticks;
                                            }
                                            // Client is new and not added to the list
                                            if (i >= _clientInfoList.Count)
                                            {
                                                _clientInfoList.Add(new ClientInfo()
                                                {
                                                    ClientEP = nm!.SenderEP!,
                                                    lastTimestamp = DateTime.Now.Ticks
                                                });
                                            }

                                            break;
                                        }

                                        sysPac = nm!.PacketData! as SystemPacketCS;
                                        _userId = sysPac!.UserID;

                                        _gameState = GameState.LOBBY_JOINED;
                                        _currPingTime = 0;

                                        break;
                                    }

                                    sysPac = nm!.PacketData! as SystemPacketCS;
                                    Int64 tempUserId = _currRandom.NextInt64();

#if DEBUG_HANDLE_MESSAGE_PRINT
                                    GD.Print($"Received Connect | {nm!.PacketData!.TimeStamp} | Id: {sysPac?.UserID ?? 0}" +
                                            $" | tempUserId: {tempUserId}");
#endif

                                    nm!.PacketData!.IsAck = 1;
                                    nm!.PacketData!.Payload = BitConverter.GetBytes(tempUserId);
                                    nm!.PacketData!.TimeStamp = DateTime.Now.Ticks;
                                    // _gameState = GameState.STARTED;
                                    _currPingTime = 0;

                                    _outgoingNMQueue.Enqueue(nm);
                                }
                                break;

                            case SubPacketType.BYE:
                                break;

                            #region LOBBY_CREATOR

                            //  LOBBY CREATOR
                            case SubPacketType.LOBBY_CREATION:
                                if (nm!.PacketData!.IsAck == 1)
                                {
                                    _gameState = GameState.LOBBY_CREATED;
                                    _currStateTime = 0;
                                    GD.Print($"-- Received LOBBY_CREATION Ack | {DateTime.Now.Ticks} --");
                                }

                                break;

                            //  LOBBY CREATOR
                            case SubPacketType.LOBBY_PING:
                                if (nm!.PacketData!.IsAck == 1)
                                {
#if DEBUG_HANDLE_MESSAGE_PRINT
                                    GD.Print($"-- Received LobbyPing | {DateTime.Now.Ticks} --");
#endif
                                }

                                break;

                            //  LOBBY CREATOR
                            case SubPacketType.LOBBY_JOIN_REQ:
                                if (nm!.PacketData!.IsAck == 0)
                                {
                                    sysPac = nm!.PacketData as SystemPacketCS;

                                    _clientAwaiting = true;
                                    Span<byte> ipAddress = sysPac!.Payload!.AsSpan(0, UINT32_SIZE);
                                    _remoteEP.Address = new IPAddress(ipAddress);
                                    _remoteEP.Port = BitConverter.ToInt32(sysPac.Payload!, UINT32_SIZE);

#if DEBUG_HANDLE_MESSAGE_PRINT
                                    GD.Print($"Received Client Join Request | Client IP: {_remoteEP.Address}" + $" | Port: {_remoteEP.Port}");
#endif
                                }

                                break;

                            #endregion LOBBY_CREATOR

                            #region LOBBY_JOINER
                            //  LOBBY JOINER
                            case SubPacketType.LOBBY_CHECK:
                                {
                                    if (nm!.PacketData!.IsAck == 1)
                                    {
                                        sysPac = nm!.PacketData as SystemPacketCS;

                                        // GD.Print(string.Join(",", sysPac.Payload!));
                                        Span<byte> ipAddress = sysPac!.Payload!.AsSpan(0, UINT32_SIZE);
                                        _remoteEP.Address = new IPAddress(ipAddress);
                                        _remoteEP.Port = BitConverter.ToInt32(sysPac.Payload!, UINT32_SIZE);
                                        _gameState = GameState.CONNECTING;
                                        _currStateTime = LOBBY_CREATION_RQST_INTERVAL;

#if DEBUG_HANDLE_MESSAGE_PRINT
                                        GD.Print($"Lobby IP: {_remoteEP.Address}" + $" | Port: {_remoteEP.Port}");
#endif
                                    }
                                }
                                break;

                            #endregion LOBBY_JOINER

                            // TODO: If no Ack received then, try again
                            case SubPacketType.START_GAME:
                                {
                                    // LOBBY_CREATOR
                                    if (nm!.PacketData!.IsAck == 1)
                                    {
#if DEBUG_HANDLE_MESSAGE_PRINT
                                        GD.Print($"START_GAME Ack Received | {nm!.PacketData!.TimeStamp}\n");
#endif
                                        break;
                                    }

                                    // LOBBY_JOINER
                                    // sysPac = nm!.PacketData as SystemPacket;

                                    nm!.PacketData!.IsAck = 1;
                                    nm!.PacketData!.Payload = null;
                                    nm!.PacketData!.TimeStamp = DateTime.Now.Ticks;
                                    _gameState = GameState.STARTED;

                                    EmitSignal(SignalName.OnGameStatusChange);
#if DEBUG_HANDLE_MESSAGE_PRINT
                                    GD.Print($"Received START_GAME | {nm!.PacketData!.TimeStamp}\n");
#endif

                                    _outgoingNMQueue.Enqueue(nm);

                                }
                                break;
                        }

                        break;

                    case PacketType.CHAT:
                        break;

                    case PacketType.ENTITY_UPDATE:
                        EntityUpdatePacketCS entPac;

                        switch (nm!.PacketData!.SubPacketType)
                        {
                            case SubPacketType.INPUT_KEY:

                                if (nm!.PacketData!.IsAck == 1)
                                {
#if DEBUG_INPUT_KEY_PRINT
									GD.Print($"INPUT_KEY Ack Received | {nm!.PacketData!.TimeStamp}\n");
#endif
                                    break;
                                }

                                entPac = nm!.PacketData! as EntityUpdatePacketCS;

#if DEBUG_INPUT_KEY_PRINT
								// GD.Print($"Received INPUT_KEY | {nm!.PacketData!.TimeStamp} | Key: {entPac?.UserKey ?? ConsoleKey.None} | packetBytes: {string.Join(", ", nm!.PacketData!.Payload!)}");
								GD.Print($"Received INPUT_KEY | {nm!.PacketData!.TimeStamp}");
#endif
                                // TODO:
                                // _currKeyPressed = (ConsoleKey)BitConverter.ToInt32(nm!.PacketData!.Payload);

                                nm!.PacketData!.IsAck = 1;
                                nm!.PacketData!.Payload = null;
                                nm!.PacketData!.TimeStamp = DateTime.Now.Ticks;


                                _outgoingNMQueue.Enqueue(nm);
                                break;
                        }
                        break;
                }
            }
        }

        private async Task HandleNetwork(CancellationToken cancelToken)
        {
            try
            {
                while (_running)
                {
                    if (_udpClient.Available > UINT32_SIZE)
                    {
                        UdpReceiveResult udpResult = await _udpClient.ReceiveAsync();
                        byte[] msgBuffer = udpResult.Buffer;
                        // GD.Print($"-- Received Network Message --");

                        NetworkMessageCS nm = new NetworkMessageCS();
                        nm.SenderEP = udpResult.RemoteEndPoint;
                        nm.PacketTime = DateTime.Now;

                        UInt32 pType = BitConverter.ToUInt32(msgBuffer, INT64_SIZE);
                        HNSPacketCS packetData = null;

                        switch ((PacketType)pType)
                        {
                            case PacketType.SYSTEM:
                                packetData = new SystemPacketCS(msgBuffer);
                                break;

                            case PacketType.CHAT:
                                break;

                            case PacketType.ENTITY_UPDATE:
                                packetData = new EntityUpdatePacketCS(msgBuffer);
#if DEBUG_NETWORK_PRINT
								GD.Print($"-- Recived ENTITY_UPDATE --");
#endif
                                break;
                        }
                        nm!.PacketData = packetData;

                        _incomingNMQueue.Enqueue(nm);
                    }

                    NetworkMessageCS sendNm;

                    for (int i = 0; i < _outgoingNMQueue.Count; i++)
                    {
                        bool sendMsg = _outgoingNMQueue.TryDequeue(out sendNm);
                        if (sendMsg)
                        {
                            byte[] msgBuffer = sendNm!.PacketData!.GetBytes();
                            await _udpClient.SendAsync(msgBuffer, msgBuffer.Length, sendNm.SenderEP);

#if DEBUG_NETWORK_PRINT
							GD.Print($"-- Sent Message | {sendNm!.PacketData!.TimeStamp} --");
#endif
                        }
                    }

                    await Task.Delay(NETWORK_INTERVAL, cancelToken);
                }
            }
            catch (ObjectDisposedException) { }
            catch (Exception ex)
            {
                GD.Print($"HandleNetwork exception | ex: {ex.Message}");
            }
        }
    }
}
