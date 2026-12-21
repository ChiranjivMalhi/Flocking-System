Project - 4 Flocking

Script - BoidGenerator.cs

Observables:
1) The required components are there and the weights for each of the force are customizable in the inspector.
2) The model is self-made low poly. I animated the wings to flap and gave a random starting point for each boid so the animations are random for each bird.
3) 4 forces - Collision Avoidance, Velocity Matching, Centering and Wander (same formula as the notes).
4) I added Banking while turning. The formula is taken from the book Foundations of Physically Based Modeling and Animation. It rotates the bird on its z axis while turning so that it looks more realistic. The Boids always keep their heads up in the correct direction.
6) Walls: The walls are handled in 2 ways, a) the boids are clamped to the boundary walls if they touch i.e. they cannot go out the boundary. b) There is a force applied to move away from the wall as they come closer.
7) Obstacles: This uses a sphere cast to see if there is an obstacle ahead, If there is, It decides on the best direction to move towards and rotates towards that instead of going through the obstacle.
8) The trail are just simple spheres with a translucent material to show air puffs.

Additional Note: If spacebar is not hit for a long time the birds keep coming back to the same point. Also I found the 2 by 3 Layout to be the best to view and see the flocking.