namespace GameSvr.Scripting
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class ScriptModuleAttribute : Attribute
    {
        public string Key { get; }
        public bool AutoRegister { get; }
        public int Order { get; set; }

        public ScriptModuleAttribute()
        {
            Key = string.Empty;
            AutoRegister = true;
        }

        public ScriptModuleAttribute(string key)
        {
            Key = key ?? string.Empty;
            AutoRegister = true;
        }

        public ScriptModuleAttribute(bool autoRegister)
        {
            Key = string.Empty;
            AutoRegister = autoRegister;
        }

        public ScriptModuleAttribute(string key, bool autoRegister)
        {
            Key = key ?? string.Empty;
            AutoRegister = autoRegister;
        }
    }
}
