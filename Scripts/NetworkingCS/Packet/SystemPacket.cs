using System;
using System.Text;
using static HideNSeek.UniversalConstantCS;

namespace HideNSeek
{
    //  SystemPacket (Connect, Bye, Ping, Ack)
    public class SystemPacketCS : HNSPacketCS
    {
        //  [ 00000000       0000          0000            0    00000 ]
        //   '--------'     '----'        '----'          '-'  '-----'
        //    TimeStamp | Packet-Type | Sub-Packet-Type | Ack |  Data

        public string? UserName;
        public Int64 UserID;
        public byte[]? UserIP;
        public UInt32 UserPort;

        // This will be used for response |
        // Receiver: userName
        // Sender: userID | Ack
        public SystemPacketCS(byte[] data) : base(data)
        {
            int dataIndex = 0;
            // TimeStamp = BitConverter.ToInt64(data, dataIndex);
            dataIndex += INT64_SIZE;

            // PacketType = (PacketType)BitConverter.ToUInt32(data, dataIndex);
            dataIndex += UINT32_SIZE;

            // SubPacketType = (SubPacketType)BitConverter.ToUInt32(data, dataIndex);
            dataIndex += UINT32_SIZE;

            IsAck = data[dataIndex];
            dataIndex++;

            // if Ack then return, as there is no data
            if (IsAck == 1 && (SubPacketType != SubPacketType.CONNECT || SubPacketType != SubPacketType.LOBBY_CHECK)) return;


            switch (SubPacketType)
            {
                // No Data
                case SubPacketType.PING:
                    UserID = BitConverter.ToInt64(data, dataIndex);

                    break;

                case SubPacketType.CONNECT:
                    if (IsAck == 1)
                        UserID = BitConverter.ToInt64(data, dataIndex);
                    else
                        UserName = Encoding.UTF8.GetString(data, dataIndex, data.Length - dataIndex);

                    break;

                case SubPacketType.BYE:
                    UserID = BitConverter.ToInt64(data, dataIndex);

                    break;

                // case SubPacketType.LOBBY_CREATION:
                //     UserID = BitConverter.ToInt64(data, dataIndex);

                //     break;

                case SubPacketType.LOBBY_CHECK:
                    if (IsAck == 1)
                    {
                        UserIP = new byte[UINT32_SIZE];
                        Array.Copy(data, dataIndex, UserIP, 0, UINT32_SIZE);
                        dataIndex += UINT32_SIZE;

                        UserPort = BitConverter.ToUInt32(data, dataIndex);
                    }

                    break;
            }
        }

        // This will be for request | Only fill Payload value
        // Sender: userName, userID
        // Receiver: userID, userName
        public SystemPacketCS(SubPacketType subType, byte isAck, string? userName = null, Int64 userID = 0, byte[]? userEp = null, UInt32 userPort = 0) : base(PacketType.SYSTEM, subType, isAck)
        {
            if (isAck == 1 && (subType != SubPacketType.CONNECT || subType != SubPacketType.LOBBY_CHECK)) return;

            switch (subType)
            {
                case SubPacketType.CONNECT:
                    if (isAck == 1)
                        Payload = BitConverter.GetBytes(userID);
                    else
                        Payload = Encoding.UTF8.GetBytes(userName!);

                    break;

                case SubPacketType.BYE:
                    Payload = BitConverter.GetBytes(userID);

                    break;

                case SubPacketType.PING:
                    Payload = BitConverter.GetBytes(userID);

                    break;

                // case SubPacketType.LOBBY_CREATION:
                //     Payload = BitConverter.GetBytes(userID);

                //     break;

                case SubPacketType.LOBBY_CHECK:
                    if (isAck == 1 && userEp != null)
                    {
                        int dataIndex = 0;
                        Payload = new byte[UINT32_SIZE + UINT32_SIZE];
                        Array.Copy(userEp, 0, Payload, dataIndex, UINT32_SIZE);
                        dataIndex += UINT32_SIZE;

                        byte[] portByte = BitConverter.GetBytes(userPort);
                        Array.Copy(portByte, 0, Payload, dataIndex, UINT32_SIZE);
                    }

                    break;
            }
        }
    }
}