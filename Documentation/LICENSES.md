# Credits and license notices

## Marine Drive geography

**© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)**. The source extract, processed centerline and road coordinate table derive from OpenStreetMap data under the [Open Database License 1.0](../GIS/ODbL.html). The [geographic accuracy report](../GIS/ACCURACY.md) documents reconstruction choices. The [extract](../GIS/source.csv), [derived data](../GIS/centerline.csv) and [projection script](../GIS/project.py) are included. Retain the attribution and database license with copies of these materials.

## Project content

The [asset inventory](../ASSET_MANIFEST.json) records the locally generated geometry, textures, effects and sounds. Buildings, shop names, street life and vehicles are artistic approximations. Kestrel GT and Krait 1000 are original designs. No manufacturer or operator endorsement is implied. The Blender file exposes selected geometry templates. Runtime meshes come from the game's own code. The WAVs are synthesized sound effects. There is no musical soundtrack.

The shop banners in CityAtlas.png and shops.png use rasterized Arial and Nirmala UI lettering from the Windows installation. The project contains no copies of these font files. The application uses engine-supplied UI text rendering. No separate public license has been assigned to original project content.

## Windows fallback

Keep the [license folder](Licenses/) with the game. The following notices correspond to installed packages used for this build.

| Component | Purpose and notice |
| --- | --- |
| CPython 3.12.10 | Interpreter and standard library. [PSF and included notices](Licenses/Python-3.12.10.txt). |
| Panda3D 1.10.16 | Engine and Direct framework. Copyright © 2008 Carnegie Mellon University. [Modified BSD terms](Licenses/panda3d-1.10.16/LICENSE.txt) and [upstream notice](https://www.panda3d.org/license/). |
| PyInstaller 6.22.3 | Executable packaging. [GPL terms and bootloader exception](Licenses/pyinstaller-6.22.3/COPYING.txt). |
| OpenSSL 3.0.16 | libcrypto-3.dll. Copyright 1998–2025 The OpenSSL Authors. [Apache 2.0](Licenses/OpenSSL-3.txt). |
| NVIDIA Cg 3.1.0013 | cg.dll and cgGL.dll, copyright © 2002–2012 NVIDIA Corporation. Proprietary [NVIDIA toolkit](https://developer.nvidia.com/cg-toolkit) components supplied with the Panda3D wheel. |
| Windows runtime | MSVCP140, VCRUNTIME140, Universal CRT and API set DLLs remain subject to Microsoft terms. |

[Panda3D's native dependency guide](https://docs.panda3d.org/1.10/python/distribution/thirdparty-licenses) lists separate licenses for compiled features. This build uses Bullet physics under the [zlib license](https://github.com/bulletphysics/bullet3/blob/master/LICENSE.txt) and the Panda3D OpenAL plug-in. The Windows OpenAL implementation is [OpenAL Soft](https://openal-soft.org/), distributed under the [GNU Lesser General Public License](Licenses/LGPL-2.1.txt). Its [upstream sources](https://github.com/kcat/openal-soft) are available separately. The wheel may also contain statically linked libraries. Relevant acknowledgments follow.

- Portions of this software are copyright © The FreeType Project (www.freetype.org). All rights reserved. See the [FreeType License](https://freetype.org/license.html).
- This software is based in part on the work of the Independent JPEG Group.
- This product includes software written by Tim Hudson (tjh@cryptsoft.com).
- See [zlib](Licenses/zlib.txt), [libpng](https://www.libpng.org/pub/png/src/libpng-LICENSE.txt), [Vorbis](https://github.com/xiph/vorbis/blob/master/COPYING) and [Ogg](https://github.com/xiph/ogg/blob/master/COPYING) for image and audio library notices.

The Windows package is a local prototype. Exact versions of embedded native dependencies and complete corresponding source packages have not been established. Before public redistribution, verify the native dependency inventory, source and relinking requirements, NVIDIA and Microsoft redistribution terms, and any additional notices for the specific binaries.

## Development tools

The Unity project references the packages in [manifest.json](../UnityProject/Packages/manifest.json). Unity editor and package usage remains subject to the corresponding Unity terms. Blender builds the editable city templates from project data. Neither editor is included in the Windows application.

[NumPy](Licenses/numpy-2.5.5/LICENSE.txt) is used for offline audio and geographic preparation. [Pillow](Licenses/pillow-13.0.0/LICENSE) is available for development image handling. Copies of notices for packaging, setuptools, altgraph, pefile, pywin32-ctypes and PyInstaller hooks are included in the versioned license directories for reference. Their presence there indicates the build environment and does not imply each package ships in the executable.
