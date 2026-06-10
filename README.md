# Unity Top-Down Multiplayer Roguelike Shooter

This is a Unity project prototype focused on top-down multiplayer gameplay, roguelike progression, procedural room generation, combat systems, enemies, bosses, inventory logic, and networked gameplay.

The project was created mainly as a practical learning project to improve my skills in Unity, C#, gameplay architecture, multiplayer logic, debugging, and building interconnected game systems.

## Project Overview

The game is a top-down roguelike/shooter where players move through rooms, fight enemies, collect upgrades, manage inventory, and progress toward boss encounters. The project includes both single-player gameplay systems and multiplayer-related functionality.

The main goal of the project was not only to create separate mechanics, but to connect them into a larger gameplay structure: player movement, combat, enemy behavior, room generation, UI, inventory, upgrades, difficulty settings, and multiplayer synchronization.

## Main Features

### Player Gameplay

The project includes several player-related systems:

* top-down player movement
* dash / teleport mechanics
* player combat logic
* player lives system
* interaction with rooms and enemies
* basic character state handling
* gameplay feedback through UI

These systems were created to practice responsive player control and to understand how different gameplay mechanics interact with each other inside a Unity project.

### Combat System

The combat part of the project includes:

* enemy spawning
* enemy behavior
* player attacks
* boss encounters
* damage handling
* basic balancing through difficulty levels
* different combat situations depending on room state

The combat system was built as a way to practice gameplay logic, object interaction, state changes, and debugging of real-time game behavior.

### Enemies and Bosses

The project contains enemy and boss-related logic, including:

* enemy movement and behavior
* room-based enemy encounters
* boss attack patterns
* boss fight structure
* enemy spawning depending on room progression
* gameplay testing and balancing attempts

One of the goals was to make enemies work not as isolated objects, but as part of the room and progression system.

### Procedural Room Generation

The project includes procedural room/map generation systems.

Implemented or tested systems include:

* room creation
* region/room logic
* progression through generated areas
* floor/chunk generation
* room-based encounters
* connection between generated rooms and gameplay events

This part of the project helped me practice procedural logic, scene structure, and handling dynamically created gameplay spaces.

### Inventory and Upgrade System

The project includes inventory and upgrade-related mechanics:

* inventory logic
* item/chip system
* player upgrades
* interaction between upgrades and player abilities
* gameplay progression through collected improvements

This system was made to practice data-driven gameplay, player progression, and interaction between different game mechanics.

### UI and Game States

The project contains UI and game-state related systems:

* gameplay UI
* player state display
* inventory-related UI
* lobby / ready state logic
* game start flow
* end / stats screen experiments
* difficulty selection logic

UI was used not just as visual elements, but as part of the gameplay flow and multiplayer/session logic.

### Multiplayer

The project includes multiplayer experiments and implementation using:

* Netcode for GameObjects
* Steam P2P / Steam integration
* lobby logic
* ready/start flow
* player connection handling
* network object spawning
* RPC calls
* basic synchronization of gameplay objects

Multiplayer was one of the most important and challenging parts of the project. I worked on connection flow, initialization order, network spawning, RPC timing, and debugging issues where clients could connect incorrectly or where gameplay objects were not synchronized properly.

### Steam P2P and Networking Debugging

During development, I worked with problems related to:

* delayed client connection
* host/client initialization order
* network objects spawning before the client was ready
* RPC calls being sent too early
* lobby and game scene transition issues
* debugging connection steps with logs

This helped me better understand that multiplayer development is not only about adding networking libraries, but also about controlling timing, initialization order, object ownership, and synchronization.

## Technologies Used

* Unity
* C#
* Netcode for GameObjects
* Steam P2P / Steam integration
* Unity UI
* Unity 2D/3D systems
* Git
* Object-oriented programming
* Gameplay architecture
* Debugging and testing

## What I Practiced

This project helped me improve in several areas:

* Unity project structure
* C# programming
* gameplay system design
* player mechanics
* enemy and boss logic
* procedural generation
* UI logic
* inventory and upgrade systems
* multiplayer logic
* network debugging
* working with RPC calls
* object spawning and synchronization
* testing and fixing gameplay issues
* connecting multiple systems into one project

## Development Focus

The main focus of the project was practical learning. I wanted to understand how larger Unity systems are built and connected together.

Instead of creating only one isolated mechanic, I worked on a project where many systems depend on each other:

* player movement affects combat
* combat depends on enemies and rooms
* rooms depend on procedural generation
* upgrades affect player gameplay
* UI reflects game state
* multiplayer requires synchronization of players and gameplay objects

This made the project useful for learning real development problems, especially debugging and system interaction.

## Current Status

The project is a prototype / learning project. It is not a finished commercial game.

Some systems are implemented, some are experimental, and some parts may require refactoring or additional polish. The main value of the project is that it shows practical work with Unity, C#, gameplay systems, and multiplayer logic.

## Possible Future Improvements

Possible improvements for the project:

* improve multiplayer stability
* refactor gameplay systems
* improve enemy AI
* add more weapons and upgrades
* improve boss fights
* polish UI and feedback
* add better animations and effects
* improve procedural generation
* add save/progression systems
* improve balance and difficulty progression
* prepare a more stable build

## About This Project

This project represents my practical experience with Unity and C#. It helped me learn how to build gameplay systems, debug problems, work with multiplayer logic, and organize a bigger game prototype.

The project is important for me because it combines many areas of game development: gameplay programming, UI, procedural generation, combat, enemies, bosses, inventory, upgrades, optimization, and networking.
