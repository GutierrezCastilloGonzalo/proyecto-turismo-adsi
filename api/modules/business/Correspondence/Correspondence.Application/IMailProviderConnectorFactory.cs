using Correspondence.Domain.Enums;

namespace Correspondence.Application;

public interface IMailProviderConnectorFactory
{
    IMailProviderConnector Resolve(MailProvider provider);
}
