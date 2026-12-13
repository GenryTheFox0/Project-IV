using System.Runtime.InteropServices;
namespace ProjectVI;

// Read-only subset of the DRS interface used by VODKA, larp-gpu/nvprofile.rs.
// The runner's "nvprofile" command can write settings, so diagnostics never invoke it.
internal static class DriverCheck
{
    [DllImport("nvapi64.dll", EntryPoint="nvapi_QueryInterface", CallingConvention=CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern IntPtr Query(uint id);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Init();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Session(out IntPtr h);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Action(IntPtr h);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Find(IntPtr h, [In,MarshalAs(UnmanagedType.LPArray,ArraySubType=UnmanagedType.U2)] char[] path,out IntPtr profile, [In, Out] byte[] app);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int ReadValue(IntPtr h, IntPtr profile, uint id,[In, Out] byte[] setting);
    static T Api<T>(uint id) where T:Delegate => Marshal.GetDelegateForFunctionPointer<T>(Query(id));
    internal static RuntimeKit.Check Read(string exe)
    {
        const string label = "Профиль NVIDIA";
        RuntimeKit.Check unknown = new(label,"Параметр драйвера прочитать не удалось","info");
        if(string.IsNullOrEmpty(exe) || exe.Length>=2048) return unknown;
        try
        {
            var end=Api<Init>(0xD22BDD7E);
            if(Api<Init>(0x0150E828)()!=0) return unknown;
            try
            {
                var close = Api<Action>(0xDAD9CFF8);
                if(Api<Session>(0x0694D52E)(out var h)!=0) return unknown;
                try
                {
                    if(Api<Action>(0x375DBD6B)(h)!=0) return unknown;
                    byte[] app=new byte[12296], val=new byte[12320];
                    BitConverter.GetBytes(app.Length | 1<<16).CopyTo(app,0);
                    BitConverter.GetBytes(val.Length | 1<<16).CopyTo(val,0);
                    var name=new char[2048];
                    exe.CopyTo(0,name,0,exe.Length);
                    var code=Api<Find>(0xEEE566B2)(h,name,out var profile,app);
                    if(code==-166) return new(label,"Привязка vodka.exe не найдена","warn");
                    if(code!=0) return unknown;
                    code=Api<ReadValue>(0x73BF8338)(h,profile,0x001ABC0F,val);
                    if(code==-160) return new(label,"Используется значение по умолчанию","info");
                    if(code!=0 || BitConverter.ToUInt32(val,4104)!=0) return unknown;
                    var value=BitConverter.ToUInt32(val,8220);
                    return new(label,$"vodka.exe  ·  0x001ABC0F = 0x{value:X8}",(value&0x40000000)!=0 ? "ok" : "info");
                } finally { close(h); }
            } finally { end(); }
        }
        catch(Exception) { return unknown; }
    }
}
