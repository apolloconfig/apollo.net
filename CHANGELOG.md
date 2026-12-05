# 更新日志

## 3.0.0（`main` → `dev`）

### 新功能

- 支持 Apollo 2.5+ 的配置增量同步，增量响应无法处理时自动回退到完整配置拉取。
- 支持通过 `Label` 参与灰度发布规则匹配。
- OpenAPI 支持 Apollo 3.0 用户访问令牌（`apollo_pat_`），可查询令牌身份、作用域及可用操作。
- OpenAPI 支持批量创建、更新和删除配置项。
- OpenAPI 支持组织列表、用户查询与管理、权限检查以及应用、Namespace、环境和集群角色用户查询。
- OpenAPI 配置项保留并暴露原始类型标记；更新时可通过 `null` 类型在 Apollo 3.0 中保留已有类型。

### 框架与兼容性

- 核心包、集成包及相关测试新增 .NET 11 目标框架支持。
- 包版本升级到 3.0 系列。
- 适配目标框架选择对应版本的 `Microsoft.Extensions.Primitives` 和 `System.Net.Http.Json`。
- 升级 YamlDotNet，并启用 .NET 11 运行时异步特性。
- 验证 Apollo 3.0 的服务发现、客户端访问密钥和 JSON Namespace 灰度发布。

### 改进

- 允许配置监听器在变更通知执行过程中安全注销。
- 重构 Apollo 客户端及配置集成实现，简化依赖、缓存、服务发现和配置管理逻辑。
- 将 OpenAPI 依赖注入扩展合并至主包，移除独立的 `Apollo.OpenApi.DependencyInjection` 项目。
- 更新 ASP.NET、ASP.NET Core 和 `Microsoft.Extensions.Configuration` 示例。
- 使用 Testcontainers 自动启动隔离的 Apollo 3.0 与 MySQL 环境，Demo 和集成测试不再依赖预先运行的服务。
- 删除已废弃的独立测试服务器宿主项目。
- 补充增量同步、灰度发布、服务发现、访问密钥、OpenAPI 用户与权限等集成测试。

### 迁移说明

- 使用 OpenAPI 依赖注入时无需再安装 `Com.Ctrip.Framework.Apollo.OpenApi.DependencyInjection`，请改用 `Com.Ctrip.Framework.Apollo.OpenApi`。
- 同一台机器上运行不同灰度标签的实例时，应分别配置 `LocalCacheDir`，避免离线缓存互相覆盖。
- 3.0 系列包含内部配置抽象与 OpenAPI 客户端重构；使用内部类型或旧扩展 API 的项目应重新编译并根据编译提示迁移。
