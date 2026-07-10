// This class is to just contain actions for the dotnet side

using System;
using Godot;

using InputEventEnum = HideNSeek.InputManagerCS.InputEventEnum;
using static HideNSeek.UniversalConstantCS;

namespace HideNSeek
{
    public static class GameEventsCS
    {
        public static Action<InputEventEnum, Vector2> OnInputMovementCS;
    }
}