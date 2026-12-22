using System.Runtime.ExceptionServices;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.Logging.Abstractions;

#pragma warning disable BL0006 // The test reads the render tree frames, which markup would merge

namespace Censio.Server.Tests;

/// <summary>
/// A renderer that gives the strings of a component's render tree frames, child components included.
/// </summary>
internal sealed class FrameRenderer : Renderer
{
    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="FrameRenderer" /> class.
    /// </summary>
    /// <param name="services">The services of the components</param>
    public FrameRenderer(IServiceProvider services)
        : base(services, NullLoggerFactory.Instance)
    {
    }

    #endregion // Constructors

    #region Methods

    /// <summary>
    /// Renders a component and gives the strings of its frames.
    /// </summary>
    /// <typeparam name="TComponent">The type of the component</typeparam>
    /// <param name="parameters">The parameters</param>
    /// <returns>The texts, markups and string attribute values, each the instance the frame holds</returns>
    public async Task<List<string>> RenderStringsAsync<TComponent>(ParameterView parameters)
        where TComponent : IComponent
    {
        var strings = new List<string>();

        await Dispatcher.InvokeAsync(async () =>
                                     {
                                         var id = AssignRootComponentId(InstantiateComponent(typeof(TComponent)));

                                         await RenderRootComponentAsync(id, parameters).ConfigureAwait(true);
                                         Collect(id, strings);
                                     })
                        .ConfigureAwait(false);

        return strings;
    }

    /// <summary>
    /// Gives the string a frame holds.
    /// </summary>
    /// <param name="frame">The frame</param>
    /// <returns>The string, or <see langword="null" /> when the frame holds none</returns>
    private static string? StringOf(RenderTreeFrame frame)
    {
        return frame.FrameType switch
               {
                   RenderTreeFrameType.Text => frame.TextContent,
                   RenderTreeFrameType.Markup => frame.MarkupContent,
                   RenderTreeFrameType.Attribute => frame.AttributeValue as string,
                   _ => null
               };
    }

    /// <summary>
    /// Adds the strings of a component's frames and of its child components' frames.
    /// </summary>
    /// <param name="componentId">The component</param>
    /// <param name="strings">The list to add to</param>
    private void Collect(int componentId, List<string> strings)
    {
        var range = GetCurrentRenderTreeFrames(componentId);
        var frames = range.Array.Take(range.Count).ToList();

        strings.AddRange(frames.Select(StringOf).OfType<string>());
        frames.Where(frame => frame.FrameType == RenderTreeFrameType.Component)
              .ToList()
              .ForEach(frame => Collect(frame.ComponentId, strings));
    }

    #endregion // Methods

    #region Renderer

    /// <inheritdoc />
    public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();

    /// <inheritdoc />
    protected override void HandleException(Exception exception)
    {
        ExceptionDispatchInfo.Capture(exception).Throw();
    }

    /// <inheritdoc />
    protected override Task UpdateDisplayAsync(in RenderBatch renderBatch)
    {
        return Task.CompletedTask;
    }

    #endregion // Renderer
}