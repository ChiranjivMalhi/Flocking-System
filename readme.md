# Bird Flocking Simulation

**Unity · C# · Procedural Animation · Boids · Obstacle Avoidance**

This project simulates a flock of animated birds flying through a 3D scene. Each bird uses nearby neighbors to decide how to steer, while a shared destination gives the flock a direction to travel. Birds bank into turns, vary their cruise speeds and wing-flap phases, and can leave short-lived trails to show their recent flight paths.

## Source code availability

I’m keeping the source code private in accordance with my Georgia Tech course policy. I’ll upload it after the semester ends.

## Screenshots

https://github.com/user-attachments/assets/0e43bc3c-a46b-4dec-a0a2-5ce7cd77f2d8

Save the images in `screenshots/` and uncomment the matching Markdown lines to display them on GitHub.

## Getting started

Once the source code is available, open the project in Unity and load the flocking scene.

1. Select the object with the **Boid Generator** component. Assign the bird prefab and set **Creature Count** to the number of birds you want to spawn.
2. Put scenery colliders on an obstacle layer and select that layer in **Obstacle Mask**.
3. Enter **Play Mode**. Press **Space** to choose a new shared destination within the flight bounds.
4. Enable **Trail** to see where each bird has flown. Toggle separation, alignment, and cohesion individually to see how each rule changes the flock.
5. Enable **Gizmos** in the Scene view to see the rectangular flight bounds.

## Inspector controls

| Control | What it changes |
| --- | --- |
| **Creature Count**, **Boid Prefab** | Set the number of birds to spawn and the prefab used for each bird. |
| **Max Speed**, **Max Acceleration**, **Rotation Speed** | Tune the speed and turning parameters. Birds receive individual cruise speeds and turn-rate multipliers at spawn. |
| **Boundary Walls** | Sets the half-extents of the flight box. Birds steer away from its edges, and their positions are constrained to the box. |
| **Obstacle Mask** | Selects which collider layers the obstacle probes check. |
| **Radius** | Sets how far a bird looks for flockmates. |
| **Collision Avoidance** | Controls separation between nearby birds. |
| **Velocity Matching** | Controls alignment with nearby birds’ velocities. |
| **Centering** | Controls cohesion toward nearby birds. |
| **Trail** | Shows each bird’s recent flight path with temporary sphere puffs. |
| `ka`, `kv`, `kc`, `w1`–`w4` | Tune how strongly the neighbor rules and wander influence steering. |
| `kphi` | Controls how much a bird banks into a turn. |

## How it works

1. **Evaluate nearby birds.** Separation steers away from close neighbors, alignment matches their velocities, and cohesion pulls toward their positions.
2. **Choose a heading.** Target steering, wall avoidance, flocking, and Perlin-noise wander contribute to a desired direction. Each bird turns toward that direction at a limited rate.
3. **Look ahead for obstacles.** Sphere casts probe the flight path. When the path is blocked, the bird checks alternate headings to find a route around the obstacle.
4. **Animate the flight.** The bird’s root banks according to how quickly its heading changes sideways. At spawn, the script supplies a random `CycleOffset` to its Animator so configured looping flap animations start at different points in the cycle.
5. **Show the recent path.** With trails enabled, birds leave small sphere puffs behind them. Each puff disappears after a short lifetime.

## Main script

| Script | Purpose |
| --- | --- |
| `BoidGenerator.cs` | Spawns birds, handles destination input, evaluates steering, updates movement and banking, and creates the optional flight trails. |
