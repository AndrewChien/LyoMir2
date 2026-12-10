# 真实地图空间索引对比

该工具只读解析 GBK/CP936 的 `src/GameSvr/DataAssets/Envir/MonGen.txt`，按刷怪数量展开真实地图分布，在同机、同输入、同查询与移动序列下比较：

- 生产候选：均匀网格 + 以 `EntityId.Index` 为槽位的侵入式桶；
- 分块位图：每空间格按 64 个实体一块存位图；
- 稀疏集合：每空间格使用稀疏 `HashSet<int>`。

固定参数为 8 格网格、12 格圆形邻域、20,000 次查询、20,000 次移动、7 个样本取中位数。所有候选必须返回相同的命中数与无序实体哈希，否则运行失败。

```powershell
dotnet run --project .\Performance\SpatialIndexComparison\Performance.SpatialIndexComparison.csproj `
  -c Release -- `
  --output .\Performance\Baselines\spatial-index-20260712.json
```

生产 `UniformGridSpatialIndex` 的查询由调用方提供 `Span<SpatialEntry>`：小结果可 `stackalloc`，大结果可租用 `ArrayPool<T>`；索引本身不创建临时 `List`，并显式报告截断。