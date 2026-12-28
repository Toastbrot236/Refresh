using Refresh.Core.Types.Data;

namespace Refresh.Interfaces.APIv4.Types.Api;

public interface IApiConvertableFrom<out TNew, in TOld> where TNew : IApiConvertableFrom<TNew, TOld>
{
    public static abstract TNew? FromOld(TOld? old, DataContext dataContext, ApiSerializationContext serializationContext);

    public static abstract IEnumerable<TNew> FromOldList(IEnumerable<TOld> oldList, DataContext  dataContext, ApiSerializationContext serializationContext);
}