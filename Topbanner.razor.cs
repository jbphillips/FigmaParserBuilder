
using Microsoft.AspNetCore.Components;

namespace Components
{
    public partial class Topbanner : ComponentBase
    {

        [Parameter] public RenderFragment? ChildContent { get; set; }
        [Parameter(CaptureUnmatchedValues = true)] public IDictionary<string, object>? AdditionalAttributes { get; set; }

        protected override void OnInitialized()
        {
            // Component initialization
        }
    }
}
