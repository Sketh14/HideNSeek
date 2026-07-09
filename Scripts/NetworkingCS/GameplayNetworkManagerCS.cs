// This wil be for managing network calls in gameplays

#define SOLO_TEST

using Godot;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

using System.Net;
using System.Net.Sockets;

using System.Threading;

using static HideNSeek.UniversalConstantCS;

namespace HideNSeek
{
	public partial class GameplayNetworkManagerCS : Node
	{
#if SOLO_TEST
		[Export] private LineEdit _testPortInputLE;
		[Export] private Button _testAddPortBt, _testOpenPortPanelNt, _testClosePortPanelBt;
		[Export] private Control _testPortPanel;

		internal enum TestPortInput { OPEN_PANEL, CLOSE_PANEL, ADD_PORT }
#endif

		private bool _running, _isHost, _clientAwaiting;
		private uint _userId;
		private double _currStateTime, _currPingTime;
		private GameState _gameState;
		private Random _currRandom;


		private UdpClient _udpClient;
		private IPEndPoint _remoteEP;
		private List<ClientInfo> _clientInfoList;
		private GameSessionAutoload _currGameSession;

		private ConcurrentQueue<NetworkMessageCS> _incomingNMQueue;
		private ConcurrentQueue<NetworkMessageCS> _outgoingNMQueue;

		private CancellationTokenSource _cts;

		~GameplayNetworkManagerCS()
		{
			Shutdown();
		}

		GameplayNetworkManagerCS()
		{
			_incomingNMQueue = new ConcurrentQueue<NetworkMessageCS>();
			_outgoingNMQueue = new ConcurrentQueue<NetworkMessageCS>();

			_cts = new CancellationTokenSource();
			_remoteEP = new IPEndPoint(IPAddress.Loopback, 0);
			_udpClient = new UdpClient(0);
			GD.Print($"Self Endpoint: {_udpClient.Client.LocalEndPoint}");

			_currRandom = new Random();

		}

		public override void _Ready()
		{
			_currGameSession = GetNode<GameSessionAutoload>("/root/GameSessionAutoload");

#if SOLO_TEST
			_clientInfoList = new List<ClientInfo>();

			_testOpenPortPanelNt.Pressed += () => TestHandlePortInput(TestPortInput.OPEN_PANEL);
			_testClosePortPanelBt.Pressed += () => TestHandlePortInput(TestPortInput.CLOSE_PANEL);
			_testAddPortBt.Pressed += () => TestHandlePortInput(TestPortInput.ADD_PORT);
#else
            _udpClient = _currGameSession.SelfUDPClient!;
            _clientInfoList = _currGameSession.ClientInfoList;
#endif

			_udpClient = _currGameSession.SelfUDPClient;
			_clientInfoList = _currGameSession.ClientInfoList;
		}

#if SOLO_TEST
		private void TestHandlePortInput(TestPortInput status)
		{
			switch (status)
			{
				case TestPortInput.ADD_PORT:
					{
						int inputPort = -1;
						int.TryParse(_testPortInputLE.Text, out inputPort);

						if(inputPort == -1) return;

						_clientInfoList.Add(new ClientInfo()
						{
							ClientEP = new IPEndPoint(IPAddress.Loopback, inputPort)
						});
					}
					break;

				case TestPortInput.CLOSE_PANEL:
					_testPortPanel.Visible = false;
					break;

				case TestPortInput.OPEN_PANEL:
					_testPortPanel.Visible = true;
					break;
			}
		}
#endif

		public override void _Process(double delta)
		{
			_currPingTime += delta;
		}

		public void Shutdown()
		{
			_running = false;
			_udpClient.Close();
			_cts.Cancel();
		}
	}
}