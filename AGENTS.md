# 项目说明

- `ChangZhouAnShunShengMingXian` 是 .NET 7 Worker Service，源码由苏州生命线项目复制，目标是从 13 库和 MQTT 取数，通过安顺 HTTP API 推送。
- 协议依据：`城市生命线燃气服务_数据治理对外开放接口-安顺.docx`。实际接口地址比文档多 `/data-governance` 前缀；实时接口由接口方补充确认为 `/data-governance/open/data/v1/ssjcAs`（文档旧名为 `ssjc`）。其余接口为 `/data-governance/open/data/v1/rqyh`、`jcd`、`jcsb`。文档写 `code=0` 成功，实际首条用户接口返回 `code=200` 且“执行成功”；客户端兼容 0/200。

# 数据范围和工作簿

- 项目选择：`ProjectTable.RegionGroupID=18`，且 `BeltlineGroupID` 属于 `ProGroupTable` 中 `RegionGroupID=18 AND GroupName LIKE '%安顺%'` 的组，共 204 个项目。首批再筛 `ProjectTable.DtuState=0`；2026-12-15 查询为 **100 个项目、106 个控制器点位、225 个探测器设备**。首次发送前代码要求恰好 100 个，变化时会停下。
- 客户填写的主文件是 `安顺生命线字段填写表_204项目.xlsx`，三张表分别 204 个用户、206 个监测点、327 个设备。保留客户已填值，不用旧的“主键修正/设施编码修订”副本覆盖主文件。
- 主键规则：用户 `shiny-{ProID}`；监测点 `shiny-{ControllerTable.IMEI}`；设备 `shiny-{ProID}-{CtrID}-{DtcID}`。点位设施编码关联用户标志，设备点位标识码关联点位标志。
- Excel 中文选项由 `Services/AnShunBaseDataWorkbook.cs` 转为接口代码。居民用户数为空（当前用户均为非居民）；同步时间由 HTTP 客户端在请求时填写。用户的切断装置为“是”。

# 已实现流程

- `Services/AnShunBaseDataSyncService.cs` 按用户 → 点位 → 设备顺序发送。`Services/AnShunSendLedger.cs` 用本地 SQLite 锁定首批名单、记录逐条发送状态；三类数据全部成功才登记完成的 ProID。首批之外的项目不会自动发送。未确认的外部请求留 Pending，需人工核对后处理，避免盲目重试。
- `DB/anshun-sent-seed.db` 是首批完成台账的发布快照（100 个已完成 ProID、431 条成功明细、0 条 Pending），随 VS 发布复制到 `DB` 目录。`AnShunSendLedger.InitializeAsync` 仅在目标机器的 ProgramData 台账不存在时导入快照；已有台账绝不覆盖。新机器首次开启实时发送也能识别这 100 个项目。后续批次完成后若要迁移到新机器，需要更新发布快照。
- `Worker.cs` 订阅 MQTT 并写 Redis 短暂缓冲，队列 key 为 `shiny.AnShunShengMingXian`；启动时先清空旧队列再订阅。`ConsumerWorker.cs` 消费，发送失败的实时消息**直接丢弃、不放回队列、不补发**。`Services/AnShunRealtimeService.cs` 把浓度变化和心跳映射到 `ssjcAs`；心跳从 `DetectorTable` 读取当前浓度；掉线经 `jcsb` 改设备状态 4，下一次心跳/浓度变化恢复为 2。仅转发基础数据已完成的项目。每条**成功发送**的心跳在写入台账后用 `LogInformation` 记录 ProID、设备/点位标识、记录标识、浓度和采集/上报时间；`Program.cs` 已启用按天文件日志，路径为 `logs/Information/YYYY-MM-DD.log`。
- `Helper/AnShunApiClient.cs` 生成 `Content-Type`、`Version=v1.0`、`Timestamp`、`AppId`、`Sign` 请求头；签名是文档格式的 MD5。使用毫秒时间戳和小写 MD5，首条用户数据已由用户用 Postman 按相同签名验证成功。文档 IP 的证书仅覆盖 `*.changzhou.gov.cn`，`Program.cs` 仅对该 IP/端口、有效证书链且 SHA-256 指纹匹配的“域名不匹配”放行；`AnShun:TlsCertificateSha256` 在两个 appsettings 中。证书变更后需更新指纹或改用对方提供的正式域名。
- `Helper/MqttHelper.cs`、`Helper/RemoteHelper.cs` 是未使用的苏州旧逻辑，不要再接入安顺流程。

# 配置、发布与当前状态

- `Properties/launchSettings.json` 让 VS 本地启动使用 `Development`；直接运行已发布程序是 `Production`。控制台标题和 UTF-8 输出已修正。
- **当前开关：Development 和 Production 的 `EnableBaseDataSend=false`、`EnableRealtimeSend=true`。** 用户明确要求实时消息错过即丢弃；新版本首次启动会清空 Redis 旧缓冲及 SQLite 中旧 `ssjc`/设备状态 Pending，基础数据成功记录保持不变。助手尚未在服务器实际启动新版本。
- `appsettings.Publish.local.json` 存放 HTTP AppSecret（取自安顺文档）、原转发软件的 MQTT/SQL 连接信息，以及用户新提供的 Redis `192.168.1.151:26379`、`db=1` 连接凭据；密码不要写进交接文档。该文件被 `.gitignore` 排除，并由项目文件复制到 VS 发布产物；发布目录含明文凭据。
- MQTT Broker 是 `192.168.1.12:1883` 的 `Shiny` 客户端；主题是 `shiny/third/gb/A8xyg8V9l6xm`。已用原 Broker 账号订阅成功，10 秒收到 6 条消息。第三方平台给的 MQTT `appSecret` 不是 Broker 登录密码。
- 台账默认在同机 `C:\ProgramData\ChangZhouAnShunShengMingXian\anshun-send.db`，以免 Debug 与 VS 发布目录不同导致重复发送。目标机器若无台账，会从发布包中的首批快照初始化；已有台账不覆盖。
- 2026-12-16 Development 已完成首批基础数据发送。实际路径比旧文档多 `/data-governance` 前缀；用户曾用 Postman 先成功提交首条用户（ProID 3178763），已手工登记到本地台账，程序跳过该用户后继续发送。最近核对台账：首批项目 100、项目完成 **100**、`rqyh` 成功 100、`jcd` 成功 106、`jcsb` 成功 225、Pending 0。逐条与 Excel 目标主键比对，漏项和多项均为 0；信息日志有 100 条“已全部成功并记录”，最新完成时间为 2026-12-16 10:04:14（北京时间）。错误日志只有此前 08:24 TLS 和 08:42 旧路径 404，两者均已处理。**这些是本地请求响应和台账证据，尚未独立核对安顺平台落库数量。** 下次操作前仍应重新读取台账。
- 2026-12-16 服务器最初因旧 Redis `localhost:6379` 报 10061；按用户要求保留 Redis，改为上述地址及队列 key。只读验证 `AUTH=OK`、`PING=PONG`、`redis_mode=standalone`、`SELECT db=1` 成功。本地主题 15 秒收到 3 条 `Heart=8`，均属首批已完成项目。服务器新日志表明 Redis 已通，但 `POST /data-governance/open/data/v1/ssjc` 返回 Spring JSON 404（`No message available`），说明该实时接口路径当前无映射；服务端已有若干 `ssjc` Pending，**本机 ProgramData 台账没有这些行，不能在本机清理服务器台账**。
- 2026-12-16 13:55 用户重新发布后仍见 `ssjc` Pending 报错；原因是服务器 ProgramData 台账不会随发布包覆盖，旧版 404 留下的 Pending 仍在。用户随后明确决定“未发送的实时消息不保留，心跳错过就错过了”，并选择**保留 Redis 短暂缓冲、失败即丢弃**。新代码因此在启动时清空旧 Redis 队列与旧实时 Pending，失败消息不再重新入队；成功的基础数据和实时记录继续保留。注意：这是新版本代码行为，尚无服务器重启后的实测结果。
- `AnShun:RealtimePath` 为 `/open/data/v1/ssjcAs`，代码默认路径同步。新版本对所有实时发送失败直接撤销该次 Pending 并丢弃消息，不自动重试；启动时 `DiscardPendingRealtimeAsync` 清空旧 `ssjc` Pending 和设备状态 Pending，**不清理基础数据成功记录**。本地临时台账测试验证清除旧 Pending 2 条、假接口失败后 Pending 0、基础项目成功记录仍为 100；构建和 Release 发布通过。旧版 `Program.cs` 仍有精确查看/清理 Pending 的维护命令，但新默认行为不再依赖手工清理。
- 2026-12-16 用户用 Postman 向 `ssjcAs` 发实时数据，最初因大写 `SJTBZT` 得到业务 `code=400`、`sjtbzt cannot be empty`；改为全部小写字段后，用户确认 Postman **成功**。`Dto/AnShun/RealtimeReading.cs` 已用 `JsonPropertyName` 将全部 13 个实时字段序列化为小写；假 HTTP 验证程序请求 URL 为 `/data-governance/open/data/v1/ssjcAs`、全部字段小写、`sjtbzt=I`、请求头齐全，`code=200` 判成功。程序自身尚未在新版本真实发送，实时开关现已开启供用户重新发布。
- 已做 C# Excel 映射预演（100/106/225）、假 HTTP 测试（浓度变化、掉线 4、恢复 2、失败后 Pending 清零）、真实基础数据 POST、构建和发布产物启动测试。基础数据接口的毫秒时间戳签名及 `code=200` 成功响应已实际通过；实时监测接口的**Postman 手工请求已成功**，程序在服务器上对新代码的真实实时转发仍待验证。

# 开发约定

- 一次只处理一个明确步骤；较大需求先拆分。只做必要的局部修改，不重写整个模块。
- 先核对对接文档与实际数据结构；资料不足时询问，不猜测接口字段、路径或生产连接信息。
- Worker/入口负责接收与调度，业务规则放在独立服务中；不要把业务逻辑或 SQL 写进接口接收层。
- 新增数据库表时包含 `Id`、`CreateTime`、`UpdateTime`、`IsDelete`；查询字段评估索引，避免冗余字段。文件只保存路径。
- 推送流程要考虑并发、重复消息、重试和幂等；外部接口成功与本地状态写入之间要有可恢复的一致性处理。
- 不把连接串、密码或令牌提交到仓库。涉及真实环境的验证前先确认可用配置。

# 下次对话优先核对

1. 先读取本文件、当前 `appsettings.*.json` 与台账实际状态；当前基础数据开关 false、实时开关 true。不要因构建成功就推断服务器实时推送已成功。
2. 首批本地台账已全部完成，下一步应向安顺平台核对实际接收/落库数量和关键关联；不要重复手动提交同一批。
3. 用户停止旧服务器进程并重新 VS 发布后，确认启动日志显示清空旧 Redis 缓冲/旧实时 Pending，检查当天逐条心跳成功日志及 `ssjc` 台账；失败消息按用户要求丢弃。后续批次仍未开启。

# 验证与输出

- 修改代码后至少运行 `dotnet build ChangZhouAnShunShengMingXian.sln`；外部推送只有在联调环境具备条件时才能判定成功。
- 沟通用中文，保持简洁；只说明修改点、验证结果和仍需确认的事项，不输出完整文件或长日志。
