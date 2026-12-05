[Apollo配置中心](https://github.com/apolloconfig/apollo)的.Net客户端，更多关于Apollo配置中心的介绍，可以查看[Apollo配置中心Wiki](https://github.com/apolloconfig/apollo/wiki)。

# 本地 Demo 和集成测试

安装并启动 Docker，首次运行需要拉取 `mysql:8.0.36` 和 `nobodyiam/apollo-quick-start:3.0.0` 镜像。集成测试通过 Testcontainers 自动启动隔离的 Apollo 和 MySQL，使用随机端口，结束后删除容器；不需要预先启动远程 Apollo。

每个 Demo 启动时都会自动创建独立的 Apollo 和 MySQL 容器，并在退出时清理，无需单独启动服务。传统 ASP.NET Demo 在首次请求触发应用启动时创建容器。容器使用随机端口，每次启动都会重新初始化数据。

如果需要手动启动一个固定端口的独立服务（Demo 不使用此服务），可在终端运行：

```powershell
dotnet run --project demo\Apollo.TestServer.Host
```

该独立服务的 Config Service 使用 `http://localhost:8080`，Portal 使用 `http://localhost:8070`，示例应用为 `SampleApp`，环境为 `LOCAL`；确保这两个端口未被占用。在服务终端按 Enter 停止并清理容器，数据库数据不会持久化。

数据库初始化脚本来自官方 [Apollo Quick Start](https://github.com/apolloconfig/apollo-quick-start/tree/f843a92147abf2996ace37407d303ba4adbd5401)，测试数据定义在 `demo\Apollo.TestServer\Sql\03-fixture.sql`。

# 一、框架集成

1. 与[Microsoft.Extensions.Configuration](https://docs.microsoft.com/zh-cn/aspnet/core/fundamentals/configuration/)集成请参考[Com.Ctrip.Framework.Apollo.Configuration文档](https://github.com/apolloconfig/apollo.net/blob/main/src/Apollo.Configuration/README.md)，完全支持IConfiguration的变动通知
2. 与[System.Configuration.ConfigurationManager](https://docs.microsoft.com/zh-cn/dotnet/api/system.configuration.configurationbuilder)集成(.net 4.7.1及以后版本)或直接使用ApolloConfigurationManager请参考[Com.Ctrip.Framework.Apollo.ConfigurationManager文档](https://github.com/apolloconfig/apollo.net/blob/main/src/Apollo.ConfigurationManager/README.md)
3. 如果想将传统的config配置（如web.config）转成json配置，可以使用[config2json](https://github.com/pengweiqhca/config2json)工具

# 二、日志输出

默认Sdk内部的日志不会输出，需要输出日志的请设置Com.Ctrip.Framework.Apollo.Logging.LogManager.LogFactory属性。

内部内实现了控制台日志
``` C#
LogManager.UseConsoleLogging(logLevel);
```

# 三、客户端设计
![client-architecture](https://github.com/apolloconfig/apollo/raw/master/doc/images/client-architecture.png)

上图简要描述了Apollo客户端的实现原理：

1. 客户端和服务端保持了一个长连接，从而能第一时间获得配置更新的推送。（通过Http Long Polling实现）
2. 客户端还会定时从Apollo配置中心服务端拉取应用的最新配置。
    * 这是一个fallback机制，为了防止推送机制失效导致配置不更新
    * 客户端定时拉取会上报本地版本，所以一般情况下，对于定时拉取的操作，服务端都会返回304 - Not Modified
    * 定时频率默认为每5分钟拉取一次，客户端也可以通过App.config设置`Apollo.RefreshInterval`或者appsettings.json设置Apollo:RefreshInterval来覆盖，单位为毫秒。
    * 支持 Apollo 2.5 及以上服务端的增量配置同步；遇到无法处理的增量响应时会尝试重新获取完整配置。
3. 客户端从Apollo配置中心服务端获取到应用的最新配置后，会保存在内存中
4. 客户端会把从服务端获取到的配置在本地文件系统缓存一份
    * 在遇到服务不可用，或网络不通的时候，依然能从本地恢复配置
5. 应用程序可以从Apollo客户端获取最新的配置、订阅配置更新通知

# 四、本地开发模式

当开发环境无法连接Apollo服务器的时候，会降级为读取本地配置文件，请先在普通模式下使用Apollo，这样Apollo会自动创建该目录并在目录下生成配置文件。

> Apollo不会实时监测文件内容是否有变化，所以如果修改了配置，需要重启应用生效。

## 4.1 本地配置目录
本地配置目录位于：
* **Mac/Linux**: /opt/data/{_appId_}/config-cache
* **Windows**: C:\opt\data\\{_appId_}\config-cache

appId就是应用的appId，如100004458。

请确保该目录存在，且应用程序对该目录有读权限。

**【小技巧】** 推荐的方式是先在普通模式下使用Apollo，这样Apollo会自动创建该目录并在目录下生成配置文件。

## 4.2 本地配置文件
本地配置文件需要按照一定的文件名格式放置于本地配置目录下，文件名格式如下：

**_{appId}+{cluster}+{namespace}.json_**

* appId就是应用自己的appId，如100004458
* cluster就是应用使用的集群，一般在本地模式下没有做过配置的话，就是default
* namespace就是应用使用配置namespace，一般是application
![client-local-cache](https://raw.githubusercontent.com/apolloconfig/apollo/master/doc/images/apollo-net-config-cache.png)

文件内容以json格式存储，比如如果有两个key，一个是request.timeout，另一个是batch，那么文件内容就是如下格式：
```json
{
    "request.timeout":"1000",
    "batch":"2000"
}
```
