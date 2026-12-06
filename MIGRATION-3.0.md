# Apollo.NET 3.0 迁移指南

## 目标框架

3.0 移除了 `net40`、`net45`、`netstandard2.0` 和 `netstandard2.1` 目标。

| 包 | 3.0 目标框架 |
| --- | --- |
| `Apollo` | `net471`、`net8.0`、`net11.0` |
| `Apollo.Configuration` | `net471`、`net8.0`、`net11.0` |
| `Apollo.ExtensionsHosting` | `net471`、`net8.0`、`net11.0` |
| `Apollo.OpenApi` | `net471`、`net8.0`、`net11.0` |
| `Apollo.ConfigAdapter.Yaml` | `net471`、`net8.0`、`net11.0` |
| `Apollo.ConfigurationManager` | `net471` |
| `Apollo.AspNetCoreHosting` | `net8.0` |

仅支持旧目标框架的项目需要继续使用 2.x，或先升级到表中的框架。

## ConfigurationManager

`ApolloConfigurationManager` 已改为内部实现，旧的 `IConfig.GetProperty` 扩展也已移除。.NET Framework 项目应通过 `AppSettingsSectionBuilder` 或 `ConnectionStringsSectionBuilder` 配置 Web.config，并从标准 API 读取：

```csharp
var value = ConfigurationManager.AppSettings["key"] ?? "defaultValue";
var connection = ConfigurationManager.ConnectionStrings["connectionName"];
```

需要多个 Namespace 时，在 builder 的 `namespace` 属性中使用逗号或分号分隔，例如 `CAT;application`。

## 配置变更通知

本项目不再提供原生 Apollo 配置变更通知接口。需要感知配置变化时，请使用 `IConfiguration` 提供的变更通知机制，例如 `ChangeToken.OnChange` 或 `IOptionsMonitor`。

## OpenAPI

`Apollo.OpenApi.DependencyInjection` 已并入 `Apollo.OpenApi`；请移除旧依赖并保留：

```csharp
services.Configure<OpenApiOptions>(options => { }).AddApolloOpenApi();
```

3.0 同时支持 consumer token 和 `apollo_pat_` 用户访问令牌：

- consumer token 写操作继续要求操作人，例如 `DataChangeCreatedBy`、`DataChangeLastModifiedBy`、删除操作人或 `ReleasedBy`。
- Apollo 3.0 用户访问令牌可以省略这些操作人字段，服务端使用令牌身份。

更新配置项时，`Item.Type` 设为 `null` 可保留 Apollo 3.0 中已有的类型。

## 本地缓存与灰度标签

使用不同 `Label` 的客户端如果在同一台机器上运行，应配置不同的 `LocalCacheDir`，防止离线缓存互相覆盖。

缺失的缓存文件不再被视为已缓存的空 Namespace。没有可用远程配置和本地缓存时，客户端会继续遵守 `StartupTimeout`，并在首次成功加载后结束等待。

## 测试环境

Demo 和集成测试通过 Testcontainers 自动创建并清理 Apollo 与 MySQL，不再使用已删除的 `Apollo.TestServer.Host` 项目。
