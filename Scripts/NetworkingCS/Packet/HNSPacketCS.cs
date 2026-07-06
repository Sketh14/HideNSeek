/*
Every single UDP packet you send carries an invisible "tax": 
a 20-byte IP header and an 8-byte UDP header.
That is 28 bytes of overhead per packet before your actual data is even read.


SystemPacket (Login, Logout, Ping)
ChatPacket (String messages)
EntityUpdatePacket (The single parser for positions, rotations, health, etc.)
*/

using System;

using System.Net;
using System.Net.Sockets;

using System.Threading.Tasks;

using System.Text;

using static HideNSeek.UniversalConstantCS;

namespace HideNSeek
{
    //  [ 00000000       0000          0000            0    00000 ]
    //   '--------'     '----'        '----'          '-'  '-----'
    //    TimeStamp | Packet-Type | Sub-Packet-Type | Ack |  Data
    public class HNSPacketCS
    {
        public PacketType PacketType;
        public SubPacketType SubPacketType;
        public Int64 TimeStamp;
        public byte IsAck;
        public byte[]? Payload { get; set; }

        public HNSPacketCS(PacketType type = PacketType.SYSTEM, SubPacketType subType = SubPacketType.PING, byte isAck = 0)
        {
            PacketType = type;
            SubPacketType = subType;
            TimeStamp = DateTime.Now.Ticks;
            IsAck = isAck;
            Payload = null;
        }

        public HNSPacketCS(byte[] data)
        {
            int dataIndex = 0;
            TimeStamp = BitConverter.ToInt64(data, dataIndex);
            dataIndex += INT64_SIZE;

            PacketType = (PacketType)BitConverter.ToUInt32(data, dataIndex);
            dataIndex += UINT32_SIZE;

            SubPacketType = (SubPacketType)BitConverter.ToUInt32(data, dataIndex);
            dataIndex += UINT32_SIZE;

            IsAck = data[dataIndex];
            dataIndex++;

            int payLoadLength = data.Length - dataIndex;
            Payload = new byte[payLoadLength];
            Array.Copy(data, dataIndex, Payload, 0, payLoadLength);
        }

        public override string ToString()
        {
            string packetDetailStr;

            int payloadSize = Payload?.Length ?? 0;
            const int PACKET_SIZE_LIMIT = 12;
            if (payloadSize == 0)
                packetDetailStr = "Empty";
            else if (payloadSize > PACKET_SIZE_LIMIT)
                packetDetailStr = Encoding.UTF8.GetString(Payload!, 0, PACKET_SIZE_LIMIT) + "...";
            else
                packetDetailStr = Encoding.UTF8.GetString(Payload!, 0, payloadSize);

            return string.Format("\n[Packet Details]: \n"
                    + "[Type]: {0}\n"
                    + "[PayloadSize]: {1}\n"
                    + "[Payload]: {2}\n",
                     SubPacketType, payloadSize, packetDetailStr);
        }

        public byte[] GetBytes()
        {
            byte[] packetByteData = new byte[(Payload?.Length ?? 0) + INT64_SIZE + UINT32_SIZE + UINT32_SIZE + 1];

            int dataIndex = 0;
            BitConverter.GetBytes((Int64)TimeStamp).CopyTo(packetByteData, dataIndex);
            dataIndex += INT64_SIZE;

            BitConverter.GetBytes((UInt32)PacketType).CopyTo(packetByteData, dataIndex);
            dataIndex += UINT32_SIZE;

            BitConverter.GetBytes((UInt32)SubPacketType).CopyTo(packetByteData, dataIndex);
            dataIndex += UINT32_SIZE;

            packetByteData[dataIndex] = IsAck;
            dataIndex++;

            Payload?.CopyTo(packetByteData, dataIndex);
            // Array.Copy(Payload, 0, packetByteData, PACKET_TYPE_SIZE, Payload.Length);

            return packetByteData;
        }

        public async Task Send(UdpClient udpClient, IPEndPoint receiverEP)
        {
            byte[] dataByte = GetBytes();
            await udpClient.SendAsync(dataByte, dataByte.Length, receiverEP);
        }
    }

    /*public class MessagePacket : HNSPacket
    {
        public MessagePacket(string msg) : base(PacketType.MESSAGE)
        {
            Payload = Encoding.UTF8.GetBytes(msg);
        }
    }*/

    // public class AckPacket : HNSPacket { public AckPacket() : base(PacketType.ACK) { } }

    public class ConnectionRqstPacket : HNSPacketCS
    {
        public ConnectionRqstPacket() : base(PacketType.SYSTEM, SubPacketType.CONNECT) { }

        public string ClientName
        {
            get { return Encoding.UTF8.GetString(Payload!); }
            set { Payload = Encoding.UTF8.GetBytes(value); }
        }
    }

    public class AcceptConnPacket : HNSPacketCS
    {
        public AcceptConnPacket(string userName) : base(PacketType.SYSTEM, SubPacketType.ACCEPT_CONNECTION)
        {
            Payload = Encoding.UTF8.GetBytes($"Welcome to the Server! {userName}");
        }
    }
}