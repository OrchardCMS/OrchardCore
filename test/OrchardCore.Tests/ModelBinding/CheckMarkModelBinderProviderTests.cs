using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.Mvc.ModelBinding;

namespace OrchardCore.Tests.ModelBinding;

public class CheckMarkModelBinderProviderTests
{
    [Fact]
    public void GetBinder_BoolType_ReturnsCheckMarkBinder()
    {
        var metadata = new EmptyModelMetadataProvider().GetMetadataForType(typeof(bool));
        var context = new Mock<ModelBinderProviderContext>();
        context.Setup(x => x.Metadata).Returns(metadata);

        var result = new CheckMarkModelBinderProvider().GetBinder(context.Object);

        Assert.IsType<CheckMarkModelBinder>(result);
    }
}
