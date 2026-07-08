using System;
using static HideNSeek.UniversalConstantCS;

namespace HideNSeek
{
    //  EntityUpdatePacket (The single parser for positions, rotations, health, etc.)
    public class EntityUpdatePacketCS : HNSPacketCS
    {
        //  [ 00000000       0000          0000            0    00000 ]
        //   '--------'     '----'        '----'          '-'  '-----'
        //    TimeStamp | Packet-Type | Sub-Packet-Type | Ack |  Data

        // All the packet types received
        public SubPacketType IncludedPackets;

        public EntityUpdatePacketCS(byte[] data) : base(data)
        {
            int dataIndex = 0;
            dataIndex += INT64_SIZE + UINT32_SIZE + UINT32_SIZE;

            IsAck = data[dataIndex];
            dataIndex++;

            // if Ack then return, as there is no data
            if (IsAck == 1) return;

            // switch (SubPacketType)
            // {
            //     case SubPacketType.INPUT_KEY:
            //         IncludedPackets = (SubPacketType)BitConverter.ToInt32(data, dataIndex);

            //         break;
            // }
        }

        // Serializing Data
        // public EntityUpdatePacketCS(SubPacketType subType, byte isAck, ConsoleKey conKey) : base(UniversalConstantCS.PacketType.ENTITY_UPDATE, subType, isAck)
        public EntityUpdatePacketCS(SubPacketType subType, byte isAck) : base(PacketType.ENTITY_UPDATE, subType, isAck)
        {
            // PacketType = conKey;
            if (isAck == 1) return;

            // switch (subType)
            // {
            //     case SubPacketType.INPUT_KEY:
            //         Payload = BitConverter.GetBytes((Int32)PacketType);

            //         break;
            // }
        }
    }
}