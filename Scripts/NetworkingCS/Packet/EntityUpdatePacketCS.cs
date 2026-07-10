using System;
using Godot;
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
        public UInt32 IncludedUpdates;
        public Vector2 InputVec2;

        public EntityUpdatePacketCS(byte[] data) : base(data)
        {
            int dataIndex = 0;
            dataIndex += INT64_SIZE + UINT32_SIZE + UINT32_SIZE;

            IsAck = data[dataIndex];
            dataIndex++;

            // if Ack then return, as there is no data
            if (IsAck == 1) return;

            switch (SubPacketType)
            {
                case SubPacketType.INPUT:
                    IncludedUpdates = (UInt32)BitConverter.ToUInt32(data, dataIndex);
                    dataIndex += UINT32_SIZE;

                    InputVec2 = new Vector2();
                    InputVec2.X = (UInt32)BitConverter.ToSingle(data, dataIndex);
                    dataIndex += UINT32_SIZE;

                    InputVec2.Y = (UInt32)BitConverter.ToSingle(data, dataIndex);

                    break;
            }
        }

        // Serializing Data
        // public EntityUpdatePacketCS(SubPacketType subType, byte isAck, ConsoleKey conKey) : base(UniversalConstantCS.PacketType.ENTITY_UPDATE, subType, isAck)
        public EntityUpdatePacketCS(SubPacketType subType, byte isAck, UInt32 includedUpdates = 0, Vector2 inputVec2 = default) : base(PacketType.ENTITY_UPDATE, subType, isAck)
        {
            if (isAck == 1) return;

            switch (subType)
            {
                case SubPacketType.INPUT:
                    {
                        int dataIndex = 0;

                        Payload = new byte[UINT32_SIZE + UINT32_SIZE + UINT32_SIZE];
                        BitConverter.GetBytes(includedUpdates).CopyTo(Payload, dataIndex);
                        dataIndex += UINT32_SIZE;

                        BitConverter.GetBytes(inputVec2.X).CopyTo(Payload, dataIndex);
                        dataIndex += UINT32_SIZE;

                        BitConverter.GetBytes(inputVec2.Y).CopyTo(Payload, dataIndex);
                    }
                    break;
            }
        }
    }
}