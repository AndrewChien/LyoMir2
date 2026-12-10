# unsafe 与硬件 Intrinsics 准入审计（2026-07-14）

## 结论

- 当前批准的生产 unsafe/显式 Intrinsics 热点：0；
- 29 个解决方案项目全部关闭 unsafe 编译；
- 生产显式 Intrinsics 引用：0；
- AVX2 只保留在隔离评估工具，且具有硬件门禁、标量回退和输出一致性验证。

## 剖析依据

固定证据为 `tests/Performance/Baselines/hotspots-20260712.md` 的 S1～S4 Trace：1,599 个 CPU 样本、671,953,592 个 AllocationTick 采样字节。CPU Top 20 和分配 Top 20 均未命中本项目的 `StringToByteAry`、`SBytePtrToString`、`RM_MAGICFIRE` 或显式 Intrinsics kernel，因此没有生产手写低级代码的准入证据。

这份 Trace 只用于否定当前准入，不用于证明这些路径永远不是热点。负载、Runtime 或数据布局变化后，必须重新剖析。

## 改造清单

| 项目 | 改造前 | 改造后 |
| --- | ---: | ---: |
| 解决方案项目 | 28 | 28 |
| `AllowUnsafeBlocks=true` 项目 | 4 | 0 |
| 生产 unsafe 代码位置 | 5 | 0 |
| 生产 `System.Runtime.Intrinsics` 文件 | 0 | 0 |
| 隔离 Intrinsics 评估文件 | 1 | 1 |
| 已有剖析证据批准的生产例外 | 0 | 0 |

具体处理：

- DBSvr、GameGate 删除无实际调用支撑的 unsafe 编译开关；
- GameSvr 的 `RM_MAGICFIRE` 将原生 `int*` 写入改为显式小端 `BinaryPrimitives`，随后关闭 unsafe 编译；
- SystemModule 的 `StringToByteAry` 改为纯托管直接编码，删除零仓库调用的 `SBytePtrToString`/私有指针 helper，随后关闭 unsafe 编译；
- `Performance.Benchmarks` 保持 `AllowUnsafeBlocks=false`，AVX2 只用于上一项向量化评估。

## 准入规则

生产 unsafe 或显式 Intrinsics 必须同时满足：

1. 方法级 Trace/Profiler 证明其为目标负载热点；
2. 与纯托管实现进行同机、同输入、交替多轮对照；
3. 硬件能力在调用前显式门禁；
4. 不支持硬件时执行相同语义的纯托管回退；
5. 覆盖空输入、短输入、向量尾部、边界值和随机对照；
6. ADR 记录适用 CPU、Runtime、收益、维护责任和回滚条件。

任一条件缺失时不得打开项目级 unsafe，也不得把评估 Intrinsics 复制进生产程序集。

## 行为验证

| 场景 | 门禁 |
| --- | --- |
| Pascal 空串 | 长度 0，缓冲为单个零字节 |
| 单字节字符 | 第 0 字节保留，后续逐字符截取低 8 位 |
| 中文字符 | GB2312 字节与旧实现一致 |
| `RM_MAGICFIRE` 整数 | `0x12345678` 输出 `78 56 34 12` |
| Intrinsics 隔离 | 生产源码无引用，评估 AVX2 有 `IsSupported` 与三条标量回退 |

## 复现

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore --nologo --filter FullyQualifiedName~UnsafeIntrinsicsPolicyTests

dotnet build .\LyoMir2.sln -c Release --no-restore --nologo
```

## 验证门禁

| 验证项 | 结果 |
| --- | --- |
| Unsafe/Intrinsics 策略专项 | 5/5 通过 |
| Robot.Core | 123/123 通过 |
| Simulation | 134/134 通过 |
| ScriptCompatibility | 2,017/2,017 通过 |
| 全解决方案 Release 构建 | 0 warning / 0 error |

## 限制

- 本项不宣称纯托管替换提升整服吞吐，只移除没有剖析依据的低级代码和全项目授权；
- `BinaryPrimitives` 可能由 JIT 内部优化，但它是受支持的纯托管 API，不构成本项目手写硬件 Intrinsics；
- BCL/JIT 内部可自行使用 Intrinsics，本策略约束的是本仓库生产源码的显式依赖；
- 外部二进制若曾直接调用未记录的指针 API，需要迁移到托管字节/Span 边界；仓库内跟踪源码不存在该调用者。
