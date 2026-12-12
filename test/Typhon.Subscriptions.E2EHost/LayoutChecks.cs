using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Typhon.Engine;
using Typhon.Protocol;

namespace Typhon.Subscriptions.E2EHost;

// The binder reads both structs as a ushort length followed by twelve bytes. Their total size is identical,
// so rejecting the second requires the actual field offset to survive native publishing.
internal static class LayoutChecks
{
    [InlineArray(12)]
    internal struct Bytes
    {
        private byte _element;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Text : IInlineUtf8Text
    {
        private ushort _length;
        public Bytes Buffer;
        public readonly int Capacity => 12;
        public readonly int Length => _length;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Reversed : IInlineUtf8Text
    {
        public Bytes Buffer;
        private ushort _length;
        public readonly int Capacity => 12;
        public readonly int Length => _length;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Say
    {
        public Text Body;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Said
    {
        public Text Body;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct BadText
    {
        public Reversed Body;
    }

    // Code is at byte 2 in memory and byte 4 when marshalled. Both versions still occupy eight bytes.
    [StructLayout(LayoutKind.Sequential, Size = 8)]
    internal struct BadEvent
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Flag
        {
            public bool Value;
        }

        private Flag _flag;
        public ushort Code;
    }

    internal static void Valid(SubscriptionsRegistry subs)
    {
        subs.Command<Say>(c => c.Field(m => m.Body, Codec.Str(12)));
        subs.Event<Said>(e => e.Broadcast().Field(m => m.Body, Codec.Str(12)));
    }

    internal static void InvalidEvent(SubscriptionsRegistry subs) =>
        subs.Event<BadEvent>(e => e.Broadcast().Field(m => m.Code, Codec.U16));

    internal static void InvalidText(SubscriptionsRegistry subs) =>
        subs.Command<BadText>(c => c.Field(m => m.Body, Codec.Str(12)));
}
