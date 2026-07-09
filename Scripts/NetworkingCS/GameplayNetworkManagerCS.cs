// This wil be for managing network calls in gameplays

#define TEST_FILL_AUTOLOAD

using Godot;

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using static HideNSeek.UniversalConstantCS;

namespace HideNSeek
{
	public partial class GameplayNetworkManagerCS : Node
	{
		private double _currStateTime;

		private UdpClient _udpClient;
		private List<ClientInfo> _clientInfoList;
		private GameSessionAutoload _currGameSession;

		public override void _Ready()
		{
			_currGameSession = GetNode<GameSessionAutoload>("/root/GameSessionAutoload");

#if TEST_FILL_AUTOLOAD
			_currGameSession.ClientInfoList.Add(new ClientInfo() { ClientEP = new IPEndPoint(IPAddress.Loopback, 0) });
			_currGameSession.ClientInfoList.Add(new ClientInfo() { ClientEP = new IPEndPoint(IPAddress.Loopback, 0) });
#endif

			_udpClient = _currGameSession.SelfUDPClient;
			_clientInfoList = _currGameSession.ClientInfoList;
		}

		public override void _Process(double delta)
		{
			_currStateTime += delta;
		}
	}
}