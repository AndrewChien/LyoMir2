namespace GameSvr.Scripting
{
    public interface IRouteProvider
    {
        /// <summary>
        /// 获取所有路线定义，用于诊断、导出与迁移检查。
        /// </summary>
        IReadOnlyCollection<RouteDefinition> GetAll();

        /// <summary>
        /// 按逻辑 Key 或旧路径获取路线定义；支持 Routes/xxx、Envir/Routes/xxx、xxx.txt 等输入。
        /// </summary>
        RouteDefinition GetByKey(string key);
    }
}
