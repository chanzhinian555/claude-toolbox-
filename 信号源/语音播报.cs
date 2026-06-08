namespace claude工作展示.信号源;

// 用 Windows SAPI COM 做 TTS 语音播报, 不需要 NuGet 包
// 自动找系统装的第一个中文语音引擎(zh-CN/zh-TW/zh-HK)
public static class 语音播报
{
    private static readonly object _锁 = new();
    private static dynamic? _voice;
    private static dynamic? _中文语音;
    private static bool _已尝试初始化;
    private static bool _有中文支持;

    public static bool 有中文支持
    {
        get
        {
            if (!_已尝试初始化) 初始化();
            return _有中文支持;
        }
    }

    // 异步播报, 返回是否启动成功
    public static bool 播报(string 文本)
    {
        if (string.IsNullOrWhiteSpace(文本)) return false;
        if (!_已尝试初始化) 初始化();
        if (_voice == null) return false;

        _ = Task.Run(() =>
        {
            try
            {
                lock (_锁)
                {
                    if (_中文语音 != null)
                    {
                        try { _voice.Voice = _中文语音; } catch { }
                    }
                    // 1 = SVSFlagsAsync (异步, SAPI 内部按调用顺序排队播报, 不打断前一句)
                    _voice.Speak(文本, 1);
                }
            }
            catch { }
        });
        return true;
    }

    private static void 初始化()
    {
        _已尝试初始化 = true;
        try
        {
            var sapiType = Type.GetTypeFromProgID("SAPI.SpVoice");
            if (sapiType == null) return;
            _voice = Activator.CreateInstance(sapiType);
            if (_voice == null) return;

            // 在系统语音里找中文
            dynamic 集合 = _voice.GetVoices();
            int 数量 = 集合.Count;
            for (int i = 0; i < 数量; i++)
            {
                dynamic v = 集合.Item(i);
                string 语言 = "";
                try { 语言 = v.GetAttribute("Language"); } catch { }
                // LCID 十六进制: 804=zh-CN, 404=zh-TW, C04=zh-HK, 1004=zh-SG
                if (语言.Equals("804", StringComparison.OrdinalIgnoreCase)
                    || 语言.Equals("404", StringComparison.OrdinalIgnoreCase)
                    || 语言.Equals("C04", StringComparison.OrdinalIgnoreCase)
                    || 语言.Equals("1004", StringComparison.OrdinalIgnoreCase))
                {
                    _中文语音 = v;
                    _有中文支持 = true;
                    break;
                }
            }
        }
        catch { /* SAPI 不可用就退回到系统提示音 */ }
    }
}
