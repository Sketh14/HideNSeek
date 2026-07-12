// This wil be for managing network calls in gameplays

#define SOLO_TEST

#define DEBUG_SYSTEM_PKT_PRINT
#define DEBUG_NETWORK_PRINT
#define DEBUG_ENTITY_PKT_PRINT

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
	public partial class GameplayNetworkManagerCS : Node
	{
#if SOLO_TEST
		[Export] private LineEdit _testPortInputLE, _testClientIDInputLE;
		[Export] private Button _testAddClientBt;
		[Export] private Button _testInitializeBt, _testOpenPortPanelNt, _testClosePortPanelBt;
		[Export] private CheckBox _testIsHostCheBox;
		[Export] private Control _testPortPanel;
		[Export] private Label _testSelfPortLabel;

		internal enum TestPortInput { OPEN_PANEL, CLOSE_PANEL, INTIALIZE, HOST_SELECT, ADD_CLIENT }
#endif

		private bool _running, _isHost, _clientAwaiting;
		private Int64 _userId;
		private double _currStateTime, _currPingTime;
		private GameState _gameState;
		private Random _currRandom;


		private UdpClient _udpClient;
		// private IPEndPoint _remoteEP;
		private int _selfID;
		private List<ClientInfo> _clientInfoList;
		public List<int> _clientIDList;
		private GameSessionAutoload _currGameSession;

		private ConcurrentQueue<NetworkMessageCS> _incomingNMQueue;
		private ConcurrentQueue<NetworkMessageCS> _outgoingNMQueue;

		private CancellationTokenSource _cts;

		[Signal] public delegate void OnInputPacketRecEventHandler(Vector2 inputVal);
		[Signal] public delegate void OnInitializedEventHandler();

		private long _testLastSentPktTimeStamp, _testLastRecPktTimeStamp;

		~GameplayNetworkManagerCS()
		{
			Shutdown();
			GameEventsCS.OnInputMovementCS -= HandleInputCalls;
		}

		GameplayNetworkManagerCS()
		{
			_incomingNMQueue = new ConcurrentQueue<NetworkMessageCS>();
			_outgoingNMQueue = new ConcurrentQueue<NetworkMessageCS>();

			_cts = new CancellationTokenSource();
			// _remoteEP = new IPEndPoint(IPAddress.Loopback, 0);

			_clientIDList = new List<int>();
			_currRandom = new Random();

			GameEventsCS.OnInputMovementCS += HandleInputCalls;
		}

		public override void _Ready()
		{
			_currGameSession = GetNode<GameSessionAutoload>("/root/GameSessionAutoload");

#if SOLO_TEST
			_udpClient = new UdpClient(0);

			_testOpenPortPanelNt.Pressed += () => TestHandlePortInput(TestPortInput.OPEN_PANEL);
			_testClosePortPanelBt.Pressed += () => TestHandlePortInput(TestPortInput.CLOSE_PANEL);
			_testInitializeBt.Pressed += () => TestHandlePortInput(TestPortInput.INTIALIZE);

			_testIsHostCheBox.ButtonDown += () => TestHandlePortInput(TestPortInput.HOST_SELECT);

			_testAddClientBt.Pressed += () => TestHandlePortInput(TestPortInput.ADD_CLIENT);

			_testClientIDInputLE.Text = "1";
#else
            _udpClient = _currGameSession.SelfUDPClient!;
			_isHost = _currGameSession.IsHost;

			InitializeManager();
#endif
			_clientInfoList = _currGameSession.ClientInfoList;

			_testSelfPortLabel.Text = "SELF PORT: " + ((IPEndPoint)_udpClient.Client.LocalEndPoint).Port.ToString();
			GD.Print($"Self Endpoint: {_udpClient.Client.LocalEndPoint} | Client Info list length: {_clientInfoList.Count}");
		}

		private void TestHandlePortInput(TestPortInput status)
		{
			switch (status)
			{
				case TestPortInput.INTIALIZE:
					_isHost = _testIsHostCheBox.ButtonPressed;
					InitializeManager();

					EmitSignal(SignalName.OnInitialized);

					break;

				case TestPortInput.ADD_CLIENT:
					{
						int inputPort = -1;
						int.TryParse(_testPortInputLE.Text, out inputPort);

						if (inputPort == -1 || inputPort == 0) return;

						int inputID = -1;
						int.TryParse(_testClientIDInputLE.Text, out inputID);

						if (inputID == -1) return;

						// _remoteEP.Port = inputPort;

						// if (!_isHost && _clientInfoList.Count > 0) return;
						if (_clientInfoList.Count == 0)
						{
							// IMP: This is only for 2 players
							_currGameSession.ClientInfoList.Add(new ClientInfo()
							{
								ClientEP = (IPEndPoint)_udpClient.Client.LocalEndPoint,
							});
							_clientIDList.Add(_isHost ? 0 : 1);
						}

						_clientInfoList.Add(new ClientInfo()
						{
							ClientEP = new IPEndPoint(IPAddress.Loopback, inputPort)
						});
						_clientIDList.Add(inputID);
					}
					break;

				case TestPortInput.CLOSE_PANEL:
					_testPortPanel.Visible = false;
					break;

				case TestPortInput.OPEN_PANEL:
					_testPortPanel.Visible = true;
					break;

				case TestPortInput.HOST_SELECT:
					_isHost = !_isHost;
					GD.Print($"Setting _isHost: {_isHost}");

					break;
			}
		}

		public int[] GetClientIDs()
		{
			return _clientIDList.ToArray();

			// int[] clientIdArr = new int[_clientInfoList.Count];

			// for (int i = 0; i < _clientInfoList.Count; i++)
			// 	clientIdArr[i] = _clientInfoList[i].c;

			// return clientIdArr;
		}

		public void InitializeManager()
		{
			GD.Print("-- InitializeManager requested --");
			_running = true;

			Task.Run(() => HandleNetwork(_cts.Token), _cts.Token);
		}

		public override void _Process(double delta)
		{
			if (!_running) return;

			HandleMessages();

			if (!_isHost)
			{
				SendPing(delta);
			}

			_currPingTime += delta;
		}

		public void Shutdown()
		{
			_running = false;
			_udpClient.Close();
			_cts.Cancel();
		}

		#region Packets

		private void SendPing(double delta)
		{
			_currPingTime += delta;

			if (_currPingTime < PING_INTERVAL) return;
			_currPingTime = 0;

			SystemPacketCS packetData = new SystemPacketCS(SubPacketType.PING, 0, null, _userId);
			// packetData.Payload = BitConverter.GetBytes(_userId);

			int index = 1;
			for (; index < _clientInfoList.Count; index++)
			{
				NetworkMessageCS nm = new NetworkMessageCS(_clientInfoList[index].ClientEP, packetData, DateTime.Now);
				_outgoingNMQueue.Enqueue(nm);
			}

#if DEBUG_RQST_PRINT
            GD.Print($"-- Enqueue Ping | {packetData.TimeStamp} --");
#endif
		}

		#endregion Packets

		private void HandleInputCalls(InputEventEnum inputEvent, Vector2 inputVec2)
		{
			// GD.Print($"-- HandleInputCalls | inputEvent: {inputEvent} | inputVec2: {inputVec2} --");
			switch (inputEvent)
			{
				case InputEventEnum.MOVEMENT:
					{
						UInt32 packets = (UInt32)EntityUpdateType.MOVEMENT;
						EntityUpdatePacketCS packetData = new EntityUpdatePacketCS(SubPacketType.INPUT, 0, packets, inputVec2);


						int index = 1;
						for (; index < _clientInfoList.Count; index++)
						{
							NetworkMessageCS nm = new NetworkMessageCS(_clientInfoList[index].ClientEP, packetData, DateTime.Now);
							_outgoingNMQueue.Enqueue(nm);
						}
					}
					break;

				case InputEventEnum.ROTATION:
					{
						UInt32 packets = (UInt32)EntityUpdateType.ROTATION;
						EntityUpdatePacketCS packetData = new EntityUpdatePacketCS(SubPacketType.INPUT, 0, packets, inputVec2);

						int index = 1;
						for (; index < _clientInfoList.Count; index++)
						{
							NetworkMessageCS nm = new NetworkMessageCS(_clientInfoList[index].ClientEP, packetData, DateTime.Now);
							_outgoingNMQueue.Enqueue(nm);
						}
					}
					break;
			}
		}

		private void HandleMessages()
		{
			NetworkMessageCS nm;
			bool haveMsg = _incomingNMQueue.TryDequeue(out nm);

			if (haveMsg)
			{
				_testLastRecPktTimeStamp = DateTime.Now.Ticks;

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
#if DEBUG_SYSTEM_PKT_PRINT
										GD.Print($"PING Ack Received | {nm!.PacketData!.TimeStamp}\n");
#endif

										break;
									}

									sysPac = nm!.PacketData! as SystemPacketCS;

#if DEBUG_SYSTEM_PKT_PRINT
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
#if DEBUG_SYSTEM_PKT_PRINT
										GD.Print($"CONNECT Ack Received | {nm!.PacketData!.TimeStamp}\n");
#endif
										if (_isHost)
										{
											_clientAwaiting = false;
											break;
										}

										sysPac = nm!.PacketData! as SystemPacketCS;
										_userId = sysPac!.UserID;

										_gameState = GameState.LOBBY_JOINED;
										_currPingTime = 0;

										// Once Ack is received from the client, it is confirmed that the client exists, so add to the list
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
									Int64 tempUserId = _currRandom.NextInt64();

#if DEBUG_SYSTEM_PKT_PRINT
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
						}

						break;

					case PacketType.CHAT:
						break;

					case PacketType.ENTITY_UPDATE:
						EntityUpdatePacketCS entPac;

						switch (nm!.PacketData!.SubPacketType)
						{
							case SubPacketType.INPUT:

								// if (nm!.PacketData!.IsAck == 1)
								// {
								// #if DEBUG_ENTITY_PKT_PRINT
								// GD.Print($"INPUT_KEY Ack Received | {nm!.PacketData!.TimeStamp}\n");
								// #endif
								// break;
								// }

								entPac = nm!.PacketData! as EntityUpdatePacketCS;
								EmitSignal(SignalName.OnInputPacketRec, entPac.InputVec2);

#if DEBUG_ENTITY_PKT_PRINT
								// GD.Print($"Received INPUT | {nm!.PacketData!.TimeStamp} | Key: {entPac?.UserKey ?? ConsoleKey.None} | packetBytes: {string.Join(", ", nm!.PacketData!.Payload!)}");
								GD.Print($"Received INPUT | {nm!.PacketData!.TimeStamp} | Vec2: {entPac.InputVec2}");
#endif
								// _currKeyPressed = (ConsoleKey)BitConverter.ToInt32(nm!.PacketData!.Payload);

								// nm!.PacketData!.IsAck = 1;
								// nm!.PacketData!.Payload = null;
								// nm!.PacketData!.TimeStamp = DateTime.Now.Ticks;

								// _outgoingNMQueue.Enqueue(nm);
								break;
						}
						break;
				}
			}
		}

		private async void HandleNetwork(CancellationToken cancelToken)
		{
			try
			{
				while (_running)
				{
					if (_udpClient.Available > UINT32_SIZE)
					{
						UdpReceiveResult udpRes = await _udpClient.ReceiveAsync();
						byte[] msgBuffer = udpRes.Buffer;

#if DEBUG_NETWORK_PRINT
						// GD.Print($"-- Recived PACKET | msgBuffer: {string.Join(", ", msgBuffer)} --");
						GD.Print($"-- Recived PACKET --");
#endif

						NetworkMessageCS nm = new NetworkMessageCS();
						nm.SenderEP = udpRes.RemoteEndPoint;
						nm.PacketTime = DateTime.Now;

						UInt32 ptype = BitConverter.ToUInt32(msgBuffer, INT64_SIZE);
						HNSPacketCS packetData = null;

						switch ((PacketType)ptype)
						{
							case PacketType.SYSTEM:
								packetData = new SystemPacketCS(msgBuffer);
								break;

							case PacketType.CHAT:
								break;

							case PacketType.ENTITY_UPDATE:
								packetData = new EntityUpdatePacketCS(msgBuffer);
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

							_testLastSentPktTimeStamp = DateTime.Now.Ticks;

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
				GD.Print($"Exception | HandleNetwork | ex: {ex.Message}");
			}
		}
	}
}