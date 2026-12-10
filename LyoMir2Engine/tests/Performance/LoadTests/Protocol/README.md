# 协议录制与重放

`Performance.LoadTests` 内置 TCP 双向协议录制代理。录制文件保存客户端到服务端、服务端到客户端的原始字节、方向与单调时钟时间戳，因此首次录制后无需真实客户端即可重复发送相同输入流。

## 录制

先让真实客户端连接 `--listen`，代理会连接实际网关 `--target`：

```powershell
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release -- --protocol record --listen 127.0.0.1:7001 --target 127.0.0.1:7000 --output .\artifacts\protocol\login.lyoreplay
```

当前命令一次录制一个 TCP 会话；按 Ctrl+C 可取消等待或录制。

## 无客户端重放

```powershell
# speed=0 表示不等待，以最大速度回放客户端输入
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release -- --protocol replay --target 127.0.0.1:7000 --input .\artifacts\protocol\login.lyoreplay --speed 0

# speed=1 按原始时序回放，并逐字节校验服务端响应
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release -- --protocol replay --target 127.0.0.1:7000 --input .\artifacts\protocol\login.lyoreplay --speed 1 --validate-server
```

`--speed 2` 表示以两倍速度重放。开启 `--validate-server` 时，服务端响应与录制不一致会返回失败，适合协议兼容回归；性能压测通常关闭响应校验。

## 自测

```powershell
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release -- --protocol self-test
```

自测在本机临时端口启动脚本化服务端，验证录制文件读写、客户端输入重放、服务端响应校验与统计。

## 文件安全边界

- 文件头包含固定魔数、格式版本和计时频率。
- 读取时校验方向、截断和最大单帧 4 MiB，拒绝异常录制文件。
- 录制代理使用 64 KiB `ArrayPool<byte>` 缓冲并确保归还。
- 录制内容可能含账号或会话数据，只能存放在受控测试制品目录，不应提交真实生产录制。
