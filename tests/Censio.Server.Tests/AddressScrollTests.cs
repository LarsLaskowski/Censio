using Bunit;

using Censio.Server.Components;

using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="AddressScroll" />.
/// </summary>
[TestClass]
public sealed class AddressScrollTests
{
    #region Constants

    /// <summary>
    /// The browser function that scrolls to an element.
    /// </summary>
    private const string ScrollFunction = "censio.scrollToElement";

    #endregion // Constants

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="AddressScrollTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public AddressScrollTests(TestContext testContext)
    {
        TestContext = testContext;
    }

    #endregion // Constructors

    #region Properties

    /// <summary>
    /// Gets the test context.
    /// </summary>
    public TestContext TestContext { get; }

    #endregion // Properties

    #region Methods

    /// <summary>
    /// The target is scrolled to once after the first render, and never again, whatever the component renders later.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task AddressScrollScrollsOncePerAddress()
    {
        // Arrange
        await using var context = new BunitContext();

        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.SetRendererInfo(new RendererInfo("Server", true));

        // Act
        var component = context.Render<AddressScroll>(parameters => parameters.Add(scroll => scroll.Target, "route-7"));

        component.Render(parameters => parameters.Add(scroll => scroll.Target, "route-7"));
        component.Render(parameters => parameters.Add(scroll => scroll.Target, "route-8"));

        // Assert
        await component.WaitForAssertionAsync(() => Assert.HasCount(1, context.JSInterop.Invocations[ScrollFunction], "The component should scroll once"), PageTestHost.WaitBound);

        Assert.AreEqual("route-7", context.JSInterop.Invocations[ScrollFunction][0].Arguments[0], "It should scroll to the first target");
    }

    /// <summary>
    /// A scroll call the browser refuses is swallowed: rendering goes on without an error.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task AddressScrollFailedScrollThrowsNothing()
    {
        // Arrange
        await using var context = new BunitContext();

        context.JSInterop.SetupVoid(ScrollFunction, _ => true).SetException(new JSException("The browser cannot scroll"));
        context.SetRendererInfo(new RendererInfo("Server", true));

        // Act
        var component = context.Render<AddressScroll>(parameters => parameters.Add(scroll => scroll.Target, "route-7"));

        // Assert
        await component.WaitForAssertionAsync(() => Assert.HasCount(1, context.JSInterop.Invocations[ScrollFunction], "The component should try to scroll"), PageTestHost.WaitBound);

        Assert.IsFalse(context.Renderer.UnhandledException.IsCompleted, "The failed call should not reach the renderer");
    }

    #endregion // Methods
}