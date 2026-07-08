using System;
using System.Net;

namespace HideNSeek
{
    public class NetworkMessageCS
    {
        public IPEndPoint? SenderEP;
        public HNSPacketCS? PacketData;
        public DateTime PacketTime;

        public NetworkMessageCS() { }

        public NetworkMessageCS(IPEndPoint senderEP, byte[] packetData, DateTime packetTime)
        {
            SenderEP = senderEP;
            PacketData = new HNSPacketCS(packetData);
            PacketTime = packetTime;
        }

        public NetworkMessageCS(IPEndPoint senderEP, HNSPacketCS packetData, DateTime packetTime)
        {
            SenderEP = senderEP;
            PacketData = packetData;
            PacketTime = packetTime;
        }
    }
}