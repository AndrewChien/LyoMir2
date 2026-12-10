# 确定性世界回放

该工具把关键世界快照、带 Tick/Sequence 的输入流和预期状态哈希保存为 JSON。引擎只使用整数状态转换、稳定输入排序和稳定实体排序，确保“同快照 + 同输入流”产生相同关键状态哈希。

```powershell
# 生成可编辑样例
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release -- --deterministic-replay create --output .\artifacts\replay\sample.json

# 连续执行 100 次并校验预期哈希
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release -- --deterministic-replay run --input .\artifacts\replay\sample.json --repeat 100

# 内置自测：20 次重复、JSON 往返、输入变异检测
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release -- --deterministic-replay self-test
```

当前快照覆盖实体 ID、地图、坐标、生命、魔法和标记；输入覆盖移动、伤害、治疗、跨图。后续 ECS/分片迁移继续复用相同 Tick/Sequence 和哈希约定扩展真实组件字段。
