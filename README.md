# Flappy Falcon

CS1447 Game Application Development - Unity Lab Assignment 3, Project Phase 3

## Cover Page Information

Imam Mohammad Ibn Saud Islamic University  
College of Computer and Information Sciences  
Computer Science Department

Game Design Documentation

Game Title: Flappy Falcon  
Student Name: [Write Your Name]  
Student ID: [Write Your ID]  
Academic Year: 2024/2025

Report formatting required by the assignment:

- Font: Times New Roman
- Font size: 14
- Alignment: left to right with justified text
- Cover page should include the university and college logos

## Game Title

The title of the developed game is Flappy Falcon. The title was selected because the main playable character is a falcon. In the game, the player can choose different falcon colors from the shop before starting the game, such as Original Falcon, Blue Falcon, Red Falcon, and Green Falcon. Therefore, the game title matches the selected character type and clearly describes the game identity.

## Game Idea

Flappy Falcon is a 2D side-scrolling game inspired by the Flappy Bird gameplay style. The player controls a falcon and tries to fly through gaps between moving pipes without losing all power. The player can jump by clicking, touching the screen, or pressing the Space key.

This game idea was selected because it is simple to understand but challenging to master. The game requires timing, focus, and quick reactions. The basic gameplay was improved by adding coins, score tracking, a power system, a shield reward, a timer, and a shop system for changing the falcon character color.

## Target Audience

The target audience for Flappy Falcon is casual players, especially students and young players who enjoy quick and challenging games. The game is suitable for this audience because it has simple controls and short gameplay sessions. The player does not need complex instructions to play, but the game is still challenging because the player must avoid obstacles, collect coins, manage power, and use the shield reward effectively.

## Game Genre

Flappy Falcon is categorized as a 2D arcade side-scrolling game. It belongs to the arcade genre because the gameplay focuses on achieving a high score, avoiding obstacles, collecting rewards, and surviving for a limited time. It is also a side-scrolling game because the obstacles move horizontally across the screen while the player controls the falcon's vertical movement.

## Character

The chosen character is a falcon. A falcon was selected because it is a flying character, which fits naturally with the Flappy Bird style gameplay. A falcon also gives the game a different identity from the original bird game. The shop system allows the player to select different falcon colors before playing, which gives the player simple customization and makes the game more personal.

## Gameplay

In Flappy Falcon, the player controls the falcon by pressing Space, clicking the mouse, or touching the screen. Each input makes the falcon jump upward. Gravity pulls the falcon down, so the player must carefully time each jump to pass between the pipes.

The game includes several gameplay systems. Pipes are spawned continuously and move toward the player. The player gains score by successfully passing pipes. Coins are placed randomly between pipes, and the player can collect them to increase the coin score. A timer is shown on the screen, and the game lasts for 60 seconds. The HUD also shows the score, best score, number of passed pipes, number of collected coins, power bar, and shield status.

The player starts with 100% power. When the falcon crashes into a pipe, the ground, or the ceiling, the power decreases by 5%. If the power reaches 0%, the game ends. When the player collects enough coins, a shield reward is activated for a limited time. While the shield is active, the falcon can crash without taking damage.

## Challenge Type

The main challenge type is obstacle avoidance. The player must avoid pipes, the ground, and the ceiling while keeping the falcon flying. The game also includes collection challenges because coins appear in different positions between pipes. This encourages the player to take risks and navigate carefully. The timer adds another challenge because the player must survive until the time finishes.

## Termination Conditions

The game can end in the following ways:

- If the 60-second timer finishes, the player wins and the final result is displayed.
- If the falcon loses all power and reaches 0%, the game ends.
- If the game-over condition occurs, the game displays the final score screen.

At the end, the game shows the total score, passed pipes, collected coins, best score, best pipes, best coins, and remaining power.

## Rewards

The game includes coins and a shield reward system. Coins are collectible rewards placed randomly between pipes. Collecting coins increases the player's score.

The shield is a survival reward. When the player collects a specific number of coins, such as 10 coins, the shield is activated for a limited time. During this time, the falcon can crash into pipes, the ground, or the ceiling without losing power. The shield is shown visually around the falcon, and the shield time is displayed on the screen.

## Future Work

Future improvements can include adding more characters, such as different falcons or other flying characters with unique abilities. More levels can also be added with different backgrounds, pipe designs, and increasing difficulty. Another improvement is adding more sound effects and background music options. The reward system can also be expanded by adding power-ups such as slow motion, double coins, temporary invincibility, or extra power recovery.

## Implemented Features

- Start menu with Easy, Hard, Play, and Shop buttons
- Shop system for selecting falcon color before playing
- Collectible coins placed between pipes in random positions
- Score system for passed pipes and collected coins
- Best score, best pipes, and best coins saved using PlayerPrefs
- 60-second timer displayed on screen
- Power system starting at 100%
- Power decreases by 5% when crashing into pipes, ground, or ceiling
- Power bar displayed in the HUD
- Shield reward activated after collecting enough coins
- Shield prevents damage for a limited time
- Final result screen showing score, pipes, coins, best values, and remaining power
- Jump sound and collision sound support

## Controls

- Space: jump
- Left mouse click: jump
- Touch screen tap: jump

## Unity Scene

Open the main scene before playing:

```text
Assets/FlappyFalcon.unity
```

If the Hierarchy only shows `Main Camera`, the wrong scene is open. Double-click the `FlappyFalcon` scene in the Project panel, then press Play.

## Main Scripts

- `Assets/Scripts/Gameplay/GameManager.cs`: controls game state, UI, timer, score, best score, shop, power, shield, and game-over flow.
- `Assets/Scripts/Gameplay/FalconController.cs`: handles player input, jumping, sound, collision detection, and hazard damage.
- `Assets/Scripts/Gameplay/ObstacleSpawner.cs`: spawns pipe pairs, pass triggers, and collectible coins.
- `Assets/Scripts/Gameplay/CoinPickup.cs`: handles coin collection.
- `Assets/Scripts/Gameplay/PipePassTrigger.cs`: increases passed-pipe score when the player passes a pipe pair.
- `Assets/Scripts/Gameplay/PipeObstacle.cs`: marks pipe objects so collisions can be detected correctly.
- `Assets/Scripts/Editor/AutoGameBuilder.cs`: optional editor tool for rebuilding the scene objects.

## Screenshots To Add To Report

Add these screenshots to the Word/PDF report:

- Figure 1: Start menu with Play, Easy, Hard, and Shop buttons.
- Figure 2: Shop menu showing falcon color selection.
- Figure 3: Gameplay screen showing timer, score, coins, pipes, power bar, and shield.
- Figure 4: Shield activated around the falcon.
- Figure 5: Final result screen showing score, coins, passed pipes, best score, and power remaining.

## Submission Checklist

- Cover page includes university and college logos.
- Game title is written as Flappy Falcon.
- Student name and ID are added.
- Academic Year 2024/2025 is added.
- Font is Times New Roman, size 14.
- Text alignment is justified.
- Screenshots are included.
- Final Unity project is submitted with the documentation.
- Assignment 1 and Assignment 2 functionality is tested before submission.
