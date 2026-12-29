# Beit Sitti (بيت ستّي)

A 3D story game made in Unity about memory and forgetting. You play Siraj, a small flame who walks through his grandmother's Damascene house and brings its lost memories back to colour.

![Siraj facing the dust of forgetting](docs/dust-chase.jpg)

| | | |
| --- | --- | --- |
| ![The courtyard](docs/courtyard.jpg) | ![The lamp](docs/lamp.jpg) | ![Siraj](docs/siraj.jpg) |

## What is in this repository

This is the **code only**. Scenes, models, textures, audio and video are left out, because some come from third parties, so the project does not run as it is.

| Folder | Contents |
| --- | --- |
| `Assets/BeitSitti/Scripts/Gameplay` | Player movement, camera, input, enemies, memory pieces, checkpoints and JSON saves |
| `Assets/BeitSitti/Scripts/Characters` | Siraj's flame moods and a Verlet-based scarf |
| `Assets/BeitSitti/Scripts/Environment` | The dust of forgetting and the grey-to-colour memory light |
| `Assets/BeitSitti/Scripts/Intro`, `UI` | Intro cinematic, lamp wiping scene, menus and settings |
| `Assets/BeitSitti/Shaders` | Flame, dust, memory colour and wipe shaders |
| `Assets/Editor` | Editor tools that build the scenes from code |
| `Tools` | Python and Blender scripts that generate meshes and textures |

Built with Unity 6 (`6000.6.11f1`), the Universal Render Pipeline, Cinemachine and the Input System. Code comments are in Arabic.
