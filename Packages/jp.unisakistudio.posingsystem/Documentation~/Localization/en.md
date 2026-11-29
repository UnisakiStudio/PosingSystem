# Unisaki Posing System 3.3.0 — English guide

Unisaki Posing System is the shared core for Kawaii Posing, Cool Posing, and related tools.
Install the purchased product and this core together using VCC or ALCOM. Use Unity 2022.3,
VRChat Avatars SDK 3.10.4+, Modular Avatar 1.16.2+, and NDMF 1.14.8+.

## Language

Choose **Language / 言語** at the top of the tool Inspector. One choice controls the
Inspector and generated VRChat menu. Re-upload the avatar after changing its language.
Your last choice is remembered for other projects belonging to the same OS user on this
computer. Without a saved choice, the tool follows the OS language and falls back to English.
All posing tools and avatars use the same language. Changing it in any tool's Inspector updates the shared preference; per-avatar language choices are ignored. Language preferences do not sync to other PCs. The language button appears only on the initial setup confirmation when no language is saved. Later language changes are made in the Inspector.

## Set up an avatar

Select a scene avatar with a VRC Avatar Descriptor in the Hierarchy, then choose
**Unisaki Studio > Add Kawaii Posing** or **Add Cool Posing**. Apply a matching avatar
preset when offered. The tool Inspector has **Features**, **Poses**, and **Avatar Setup**
tabs. Choose the poses and optional controls you want, adjust the fit, then upload normally.
Use **Update prebuild** after changing settings if you use cached prebuild data.

## Edit the radial menu and create folders

Drag from the library onto the wheel to place the same control in several locations. Adding a disabled feature turns it on. Enter a folder name, press + and drag items into it. Open the pose selector to browse enabled poses by type. To use a pose placed outside its original type, open its entry in the game menu and select the pose inside.

You can place the same item in several menus. Dropping its last copy in the trash turns the corresponding feature off. Turn it back on in the Features tab to restore the item.

## Detailed manuals

Open **Manual** on the purchased product's Inspector for its offline guide in the selected language.
The product's `Documentation~/UserGuide.en.html` contains installation, avatar fitting,
VRChat controls, pose editing, parameter memory, updating, and troubleshooting.
Standard pose names are translated for display; custom names, avatar names, asset filenames,
saved object names, and parameter identifiers preserve their original spelling.
Thirty languages can be selected. The bundled Inspector, setup dialogs, standard pose names
and generated menus have complete display catalogs for every selection. Offline documentation is provided for each selectable language.

[30-language quick references](../QuickReference/index.html) cover the feature explanations and standard pose-name tables. These are concise references; use the language index for the full documentation.

## Licensing and support

Use the installer downloaded from the store where you purchased the product. Product licenses
keep their existing per-user registry/file storage and remain separate from EditorPrefs.
Read the original agreements included with the package. The existing English shared-system
agreement is a reference translation; each product's agreement is also supplied separately.

Support: https://help.unisakistudio.jp/
Illustrated manuals (Japanese): https://docs.unisakistudio.jp/

[🌐](index.md)
