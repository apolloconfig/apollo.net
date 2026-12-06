# 一、直接使用

> 安装[Com.Ctrip.Framework.Apollo.OpenApi](https://www.nuget.org/packages/Com.Ctrip.Framework.Apollo.OpenApi)包

``` C#
var factory = new OpenApiFactory(new OpenApiOptions
{
    PortalUrl = new Uri("http://localhost:8070"),
    Token = "<consumer-token-or-user-access-token>"
});
```

`Token` 接受现有 consumer token 或 Apollo 3.0 的 `apollo_pat_` 用户访问令牌；用户令牌自动通过 Bearer 认证。

3.0 目标框架为 `.NET Framework 4.7.1`、`.NET 8` 和 `.NET 11`，不再提供 `net40`、`net45`、`netstandard2.0` 和 `netstandard2.1` 目标。

# 二、使用依赖注入

``` C#
services.Configure<OpenApiOptions>(options => { }).AddApolloOpenApi();
```
然后注入`IOpenApiFactory`

# 三、使用方式
更多请参考`IOpenApiFactory`的方法以及其返回值的扩展方法。

配置项 `Item.Type` 支持 Apollo 的类型标记：0 为字符串、1 为数字、2 为布尔值、3 为 JSON。更新时设为 `null` 可在 Apollo 3.0 保留原类型。

通过任一 OpenAPI 客户端的 `GetUserTokenCapabilities()` 可查询当前用户令牌的身份、作用域和可用操作；具体资源是否允许访问仍取决于作用域和用户权限。

Apollo 3.0 提供批量配置项接口：`BatchCreateItems`、`BatchUpdateItems` 和 `BatchDeleteItems`；consumer token 需指定操作人，用户令牌可省略操作人并由服务端使用令牌身份。

单项创建、更新、删除和发布接口同样支持 Apollo 3.0 用户令牌省略操作人。使用 consumer token 时，调用方仍需提供 `DataChangeCreatedBy`、`DataChangeLastModifiedBy`、删除操作人或 `ReleasedBy`。

通过 `GetOrganizations()` 可获取 Portal 配置的组织列表。

Apollo 3.0 的 `SearchUsers`、`GetUser`、`SaveUser`、`SetUserEnabled` 提供用户管理；调用方需要 `ManageUsers` 权限，consumer token 修改用户时必须提供有效操作人。

通过 `GetAppPermission`、`GetNamespacePermission`、`GetEnvNamespacePermission`、`GetClusterNamespacePermission` 和 `GetRootPermission` 可查询用户权限。
应用、Namespace、环境及集群的角色用户可分别通过 `GetAppRoleUsers`、`GetNamespaceRoleUsers`、`GetEnvNamespaceRoleUsers` 和 `GetClusterNamespaceRoleUsers` 查询。
