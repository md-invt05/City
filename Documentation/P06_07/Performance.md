# Unity Editor performance at 1920x1080

Same stationary player camera; 3 s warmup + 10 s sample each. No accelerated physics during timing.

Static P06 scene, dynamic objects disabled: 54,0 FPS; median=18,70 ms; p95=25,79 ms

12 cars + 12 pedestrians + shuttle train: 49,7 FPS; median=20,02 ms; p95=22,28 ms

FPS decrease relative to matched static scene: 7,9%; limit reduction indicated: False

Animated pedestrians in Walk state: 12 / 12