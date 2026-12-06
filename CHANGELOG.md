# 更新日志

完整迁移说明见 [MIGRATION-3.0.md](MIGRATION-3.0.md)。

## 3.0.0

### 新功能

- 支持 Apollo 2.5+ 的配置增量同步，增量响应无法处理时自动回退到完整配置拉取。
- 支持通过 `Label` 参与灰度发布规则匹配。
- OpenAPI 支持 Apollo 3.0 用户访问令牌（`apollo_pat_`），可查询令牌身份、作用域及可用操作。
- OpenAPI 支持批量创建、更新和删除配置项。
- OpenAPI 支持组织列表、用户查询与管理、权限检查以及应用、Namespace、环境和集群角色用户查询。
- OpenAPI 配置项保留并暴露原始类型标记；更新时可通过 `null` 类型在 Apollo 3.0 中保留已有类型。

### 框架与兼容性

- `Apollo`、`Apollo.OpenApi` 及相关测试新增 .NET 11 目标框架支持；其他集成包继续支持 .NET Framework 4.7.1 和 .NET 8。
- 包版本升级到 3.0 系列。
- 适配目标框架选择对应版本的 `Microsoft.Extensions.Primitives` 和 `System.Net.Http.Json`。
- 升级 YamlDotNet，并为 .NET 11 目标启用运行时异步特性。
- 验证 Apollo 3.0 的服务发现、客户端访问密钥和 JSON Namespace 灰度发布。

### 改进

- 允许配置监听器在变更通知执行过程中安全注销。
- 重构 Apollo 客户端及配置集成实现，简化依赖、缓存、服务发现和配置管理逻辑。
- 将 OpenAPI 依赖注入扩展合并至主包，移除独立的 `Apollo.OpenApi.DependencyInjection` 项目。
- 更新 ASP.NET、ASP.NET Core 和 `Microsoft.Extensions.Configuration` 示例。
- 使用 Testcontainers 自动启动隔离的 Apollo 3.0 与 MySQL 环境，Demo 和集成测试不再依赖预先运行的服务。
- 删除已废弃的独立测试服务器宿主项目。
- 补充增量同步、灰度发布、服务发现、访问密钥、OpenAPI 用户与权限等集成测试。
- OpenAPI 与配置服务客户端可安全处理成功和错误响应中的空 HTTP Content。

### 迁移说明

- 使用 OpenAPI 依赖注入时无需再安装 `Com.Ctrip.Framework.Apollo.OpenApi.DependencyInjection`，请改用 `Com.Ctrip.Framework.Apollo.OpenApi`。
- 同一台机器上运行不同灰度标签的实例时，应分别配置 `LocalCacheDir`，避免离线缓存互相覆盖。
- 3.0 不再提供 `net40`、`net45`、`netstandard2.0` 和 `netstandard2.1` 目标。`Apollo` 与 `Apollo.OpenApi` 支持 `net471`、`net8.0` 和 `net11.0`；`Apollo.Configuration`、`Apollo.ExtensionsHosting` 与 `Apollo.ConfigAdapter.Yaml` 支持 `net471` 和 `net8.0`；`Apollo.ConfigurationManager` 支持 `net471`。
- `Apollo.ConfigurationManager` 不再公开 `ApolloConfigurationManager` 或 `IConfig.GetProperty`。.NET Framework 项目应通过 `AppSettingsSectionBuilder`、`ConnectionStringsSectionBuilder` 配置 Web.config，并使用 `System.Configuration.ConfigurationManager` 读取配置。
- 本项目不再提供原生 Apollo 配置变更通知接口；需要感知配置变化时，请使用 `IConfiguration` 提供的变更通知机制，例如 `ChangeToken.OnChange` 或 `IOptionsMonitor`。
- OpenAPI 写操作对 consumer token 仍需提供操作人；Apollo 3.0 用户访问令牌可省略 `DataChangeCreatedBy`、`DataChangeLastModifiedBy`、删除操作人和 `ReleasedBy`，服务端会使用令牌身份。
- 3.0 系列包含内部配置抽象与 OpenAPI 客户端重构；使用内部类型或旧扩展 API 的项目应重新编译并根据编译提示迁移。
