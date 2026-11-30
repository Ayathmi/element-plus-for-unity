# Element Plus for Unity

Element Plus for Unity ports the Element Plus component library to Unity 7 UI Toolkit. The preview covers every default installer entry from the pinned upstream revision. Each visual entry has its own UXML template. The stylesheets share the Element Plus light palette in `Runtime/Styles/ElementPlus.uss`.

## Install and preview

Install the package from `package.json` with Package Manager, or embed the package directory under `Packages/com.thewintering.element-plus`. The package has no dependencies beyond UI Toolkit.

Import the relevant gallery from the package’s Samples tab. Open its UXML in UI Builder for a preview. For interaction, assign the UXML to a `UIDocument` with `PanelSettings`. Where a gallery includes a C# component, add that component to the same GameObject to populate sample data or connect actions.

| Gallery | Examples |
| --- | --- |
| Component Gallery | Basic controls, general displays, layout, forms, selected panes, pagination, and choice lists |
| Picker Gallery | Date, time and color selection including bounds and ranges |
| Collection Gallery | Table and tree data, transfer, virtual lists and grids, and scroll events |
| Overlay Gallery | Dialog, drawer, anchored popup, transient feedback and media |
| Utility Gallery | Guided tours, watermarks, accordion sections and carousel slides |

## Use the preview controls

Use the individual UXML templates under `Runtime`, or place `ElementPlus.UI` elements directly under a root that loads the applicable family stylesheet. UI Builder exposes the controls in its custom controls library. For programmatic creation, load the corresponding stylesheet on a parent visual element and create the controls using the `ElementPlus.UI` namespace.

| Usage | API |
| --- | --- |
| Use a form | Put supported fields inside named `ElFormItem` elements. Set `Required` or assign a validator, then call `ElForm.Submit()` |
| Provide choices | Give `ElSelect` declarative `ElOption` children or call `SetOptions`. Use `ElSelectV2` for recycled rows and `ElCascaderPanel` for nested groups |
| Load images and upload files | Supply the image provider, file picker or transport callback through the public runtime APIs |
| Handle a tag dismissal | Subscribe to `ElTag.CloseRequested` and remove or hide the tag as appropriate |

The [port inventory](Documentation~/PortInventory.md) describes the behaviors available in this preview and the remaining parity work.

## Project integration

The package and sample assemblies are independent, non-hot-update assemblies in The Wintering. Develop and validate the port in the Unity project, then synchronize the embedded package contents to the root of `element-plus-for-unity`. Keep the Unity metadata and the repository’s Git data in place. A Unity Package Manager tarball can be made from the package root with Unity's `Client.Pack` API.

The Wintering’s themed component copy is scheduled after behavior and presentation acceptance of the library port.

The upstream source and the adapted stylesheet use the [MIT license](LICENSE.md).
