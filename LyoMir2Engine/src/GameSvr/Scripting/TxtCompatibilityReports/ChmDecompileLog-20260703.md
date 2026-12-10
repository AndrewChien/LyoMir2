# 四引擎 CHM 解包与抽取对账日志

记录时间：2026-07-03

## 解包方式

- 工具：Windows 原生 `C:\WINDOWS\hh.exe`
- 命令格式：`hh.exe -decompile <输出目录> <CHM 文件>`
- 本次临时输出根目录：`C:\Users\lyo\AppData\Local\Temp\LyoMir2ChmDecompile-20260703145125`
- 说明：临时解包目录只用于对账页面、HHC/HHK 与文件数量；仓库中保留本日志和标准化 inventory，不提交原始 HTML/图片/CSS 产物。

## 解包统计

| 引擎 | CHM | 总文件数 | HTML 页 | HHC | HHK | 失败页 |
|---|---|---:|---:|---:|---:|---:|
| ApexM2 | `脚本命令兼容\ApexM2引擎帮助文档V8.CHM` | 938 | 763 | 1 | 1 | 0 |
| GeeM2 | `脚本命令兼容\GeeM2引擎帮助文档.CHM` | 938 | 764 | 1 | 1 | 0 |
| 翎风 | `脚本命令兼容\翎风引擎帮助文档.CHM` | 1038 | 843 | 1 | 1 | 0 |
| 翎风HAOM2 | `脚本命令兼容\翎风引擎帮助文档HAOM2.CHM` | 1030 | 835 | 1 | 1 | 0 |

## TXT 抽取对账

| 引擎 | HTML 页 | TXT 相关主题页 | 非 TXT 范围页 | 表格行数 | 去重命令/变量/触发名 |
|---|---:|---:|---:|---:|---:|
| ApexM2 | 763 | 606 | 157 | 3062 | 1843 |
| GeeM2 | 764 | 603 | 161 | 2935 | 1741 |
| 翎风 | 843 | 668 | 175 | 3622 | 2133 |
| 翎风HAOM2 | 835 | 660 | 175 | 3545 | 2091 |

非 TXT 范围页包括图片/CSS/脚本资源说明、纯业务介绍、未出现 TXT 命令/变量/触发语义的主题页，以及当前抽取口径明确排除的非脚本资料页；四份完整表中的 TXT 相关主题均已分类到 TXT 子类。

## 标准化产物

- `EngineCommandInventory.json`：13,164 条来源记录，2,901 个 CanonicalKey。
- `EngineCommandInventory.md`：按引擎、TXT 子类和明细输出可读清单。
- `Build-EngineCommandInventory.ps1`：从四份完整表重新生成 inventory 的脚本；脚本源码保持 ASCII，读写产物使用 UTF-8 无 BOM。

## 结论

- 四份 CHM 均可通过 `hh.exe -decompile` 解包。
- 每份 CHM 均包含 1 个 HHC 与 1 个 HHK 索引。
- GeeM2 的 `IDH_Topic*.htm` 主题层级已在既有完整表的 `CHM目录` 字段中还原，inventory 保留该字段作为 `TopicPath`。
- 本阶段只完成资料抽取和标准化，不代表具体命令已迁移实现。
