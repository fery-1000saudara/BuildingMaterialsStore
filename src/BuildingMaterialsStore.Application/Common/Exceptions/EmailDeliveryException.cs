namespace BuildingMaterialsStore.Application.Common.Exceptions;

public sealed class EmailDeliveryException(string message, Exception? innerException = null)
    : Exception(message, innerException);
