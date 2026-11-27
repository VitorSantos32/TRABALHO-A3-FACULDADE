using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Zyrex.Protection
{

    internal static class VMProtectSDK
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Begin(string name)
        {
            try { Native.VMProtectBegin(name); } catch { }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void BeginVirtualization(string name)
        {
            try { Native.VMProtectBeginVirtualization(name); } catch { }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void BeginMutation(string name)
        {
            try { Native.VMProtectBeginMutation(name); } catch { }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void End()
        {
            try { Native.VMProtectEnd(); } catch { }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool IsProtected()
        {
            try { return Native.VMProtectIsProtected(); } catch { }
            return false;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool IsDebuggerPresent(bool checkKernel)
        {
            try { return Native.VMProtectIsDebuggerPresent(checkKernel); } catch { }
            return false;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool IsVirtualMachinePresent()
        {
            try { return Native.VMProtectIsVirtualMachinePresent(); } catch { }
            return false;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool IsValidImageCRC()
        {
            try { return Native.VMProtectIsValidImageCRC(); } catch { }
            return true;
        }

        private static class Native
        {
            [DllImport("VMProtectSDK64.dll", EntryPoint = "VMProtectBegin", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
            public static extern void VMProtectBegin(string name);

            [DllImport("VMProtectSDK64.dll", EntryPoint = "VMProtectBeginVirtualization", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
            public static extern void VMProtectBeginVirtualization(string name);

            [DllImport("VMProtectSDK64.dll", EntryPoint = "VMProtectBeginMutation", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
            public static extern void VMProtectBeginMutation(string name);

            [DllImport("VMProtectSDK64.dll", EntryPoint = "VMProtectEnd", CallingConvention = CallingConvention.Cdecl)]
            public static extern void VMProtectEnd();

            [DllImport("VMProtectSDK64.dll", EntryPoint = "VMProtectIsProtected", CallingConvention = CallingConvention.Cdecl)]
            public static extern bool VMProtectIsProtected();

            [DllImport("VMProtectSDK64.dll", EntryPoint = "VMProtectIsDebuggerPresent", CallingConvention = CallingConvention.Cdecl)]
            public static extern bool VMProtectIsDebuggerPresent(bool checkKernel);

            [DllImport("VMProtectSDK64.dll", EntryPoint = "VMProtectIsVirtualMachinePresent", CallingConvention = CallingConvention.Cdecl)]
            public static extern bool VMProtectIsVirtualMachinePresent();

            [DllImport("VMProtectSDK64.dll", EntryPoint = "VMProtectIsValidImageCRC", CallingConvention = CallingConvention.Cdecl)]
            public static extern bool VMProtectIsValidImageCRC();
        }
    }
}
