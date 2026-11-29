USE ApolloPortalDB;
INSERT INTO Consumer (Id, AppId, Name) VALUES (1, 'test-client', 'Test client');
INSERT INTO ConsumerToken (ConsumerId, Token) VALUES (1, 'local-test-token');
INSERT INTO ConsumerRole (ConsumerId, RoleId) VALUES (1, 1), (1, 2), (1, 3);
INSERT INTO Consumer (Id, AppId, Name) VALUES (2, 'user-management-test', 'User management test client');
INSERT INTO ConsumerToken (ConsumerId, Token) VALUES (2, 'local-user-management-token');
INSERT INTO Permission (Id, PermissionType, TargetId) VALUES (6, 'ManageUsers', 'SystemRole');
INSERT INTO Role (Id, RoleName) VALUES (4, 'ManageUsers+SystemRole');
INSERT INTO RolePermission (RoleId, PermissionId) VALUES (4, 6);
INSERT INTO ConsumerRole (ConsumerId, RoleId) VALUES (2, 4);
INSERT INTO UserToken (UserId, Name, TokenPrefix, TokenHash, Scopes, Expires)
VALUES ('apollo', 'local fixture', 'test1234',
        SHA2('apollo_pat_test1234_demo-only-secret', 256),
        '{"operations":["config:read"],"appIds":["SampleApp"],"envs":["LOCAL"]}',
        DATE_ADD(NOW(), INTERVAL 1 DAY));

USE ApolloConfigDB;
UPDATE Item SET `Value` = '00:00:30' WHERE NamespaceId = 1 AND `Key` = 'timeout';
INSERT INTO Item (NamespaceId, `Key`, `Value`, LineNum) VALUES
  (1, 'ConnectionStrings:abc', 'Test connection string', 3),
  (1, 'system:serviceModel:client', '<client><endpoint binding="basicHttpBinding" address="http://localhost:1234" name="test" contract="test" /></client>', 4),
  (1, 'MaxValue', '100', 5),
  (1, 'map:defg', '456', 6),
  (1, 'Element:name', 'jkl', 7),
  (1, 'Element:value', '300:00:304', 8);
UPDATE `Release` SET Configurations = JSON_OBJECT(
  'timeout', '00:00:30',
  'ConnectionStrings:abc', 'Test connection string',
  'system:serviceModel:client', '<client><endpoint binding="basicHttpBinding" address="http://localhost:1234" name="test" contract="test" /></client>',
  'MaxValue', '100',
  'map:defg', '456',
  'Element:name', 'jkl',
  'Element:value', '300:00:304'
) WHERE Id = 1;
INSERT INTO `Release` (`Id`, `ReleaseKey`, `Name`, `AppId`, `ClusterName`, `NamespaceName`, `Configurations`)
VALUES (2, 'gray-test-release', 'gray-test', 'SampleApp', 'gray-test', 'application',
        JSON_OBJECT('MaxValue', '777', 'timeout', '00:00:30'));
INSERT INTO `GrayReleaseRule` (`AppId`, `ClusterName`, `NamespaceName`, `BranchName`, `Rules`, `ReleaseId`)
VALUES ('SampleApp', 'default', 'application', 'gray-test',
        '[{"clientAppId":"SampleApp","clientLabelList":["canary &/+"]}]', 2);
INSERT INTO AppNamespace (Name, AppId, Format) VALUES ('settings.json', 'SampleApp', 'json');
INSERT INTO `Release` (Id, ReleaseKey, Name, AppId, ClusterName, NamespaceName, Configurations)
VALUES (3, 'json-normal', 'json-normal', 'SampleApp', 'default', 'settings.json',
        JSON_OBJECT('content', '{"feature":{"mode":"normal"}}')),
       (4, 'json-gray', 'json-gray', 'SampleApp', 'gray-test', 'settings.json',
        JSON_OBJECT('content', '{"feature":{"mode":"canary"}}'));
INSERT INTO GrayReleaseRule (AppId, ClusterName, NamespaceName, BranchName, Rules, ReleaseId)
VALUES ('SampleApp', 'default', 'settings.json', 'gray-test',
        '[{"clientAppId":"SampleApp","clientLabelList":["canary &/+"]}]', 4);
