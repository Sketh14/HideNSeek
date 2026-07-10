using System;

namespace HideNSeek
{
    public class UniversalConstantCS
    {
        public enum GameState
        {
            NOT_STARTED, STUN_CHECK, REMOTE_IP_SET, CONNECTING, STARTED, QUIT,
            LOBBY_CREATION, LOBBY_CHECK, LOBBY_CREATED, LOBBY_JOINED
        }

        public enum PacketType : UInt32
        {
            SYSTEM = (1 << 0),
            CHAT = (1 << 1),
            ENTITY_UPDATE = (1 << 2),
        }

        public enum SubPacketType : UInt32
        {
            // GAME
            PING = (1 << 0),
            ACK = (1 << 1),
            CONNECT = (1 << 2),
            BYE = (1 << 3),
            MESSAGE = (1 << 4),
            ACCEPT_CONNECTION = (1 << 5),
            INPUT_KEY = (1 << 6),

            // LOBBY
            LOBBY_CREATION = (1 << 7),
            LOBBY_CHECK = (1 << 8),
            LOBBY_PING = (1 << 9),
            LOBBY_JOIN_REQ = (1 << 10),
            LOBBY_JOINED = (1 << 11),

            // GAME
            START_GAME = (1 << 12),
            INPUT = (1 << 14),

            TEST = (1 << 30)
        }

        public enum EntityUpdateType : UInt32
        {
            MOVEMENT = (1 << 0),
            ROTATION = (1 << 1)
        }

        public const double LOBBY_CREATION_RQST_INTERVAL = 2, LOBBY_CHECK_INTERVAL = 3, LOBBY_PING_INTERVAL = 1;
        public const int NETWORK_INTERVAL = 200, LOBBY_HOLE_PUNCH_INTERVAL = 1;

        public const int GOOGLE_CLOUD_PORT = 8439;

        public const int PACKET_TYPE_SIZE = 4;
        public const int UINT32_SIZE = sizeof(UInt32);
        public const int INT64_SIZE = sizeof(Int64);

        public const string TEST_USERNAME_CLIENT1 = "Client1", TEST_USERNAME_CLIENT2 = "Client2";

        public const int GAME_LOOP_INTERVAL = 300;
        public const double PING_INTERVAL = 8, INIT_CONN_INTERVAL = 0.2;            // OG_PING_INTERVAL = 2
    }
}