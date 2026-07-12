using Godot;

using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace HideNSeek
{
	public class ClientInfo
	{
		public IPEndPoint ClientEP;
		public long lastTimestamp;
		// public int ClientID;

		public ClientInfo()
		{
			ClientEP = new IPEndPoint(IPAddress.Any, 0);
		}
	}

	public partial class GameSessionAutoload : Node
	{
        public List<ClientInfo> ClientInfoList;
		public UdpClient SelfUDPClient;
		public bool IsHost;

		public GameSessionAutoload()
		{
			ClientInfoList = new List<ClientInfo>();
		}
	}
}