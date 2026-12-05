# Excavator art rig checkpoint

NOT a playable excavator yet. Hydraulic visuals, hollow bucket physics, collision constraints, capture/release, and runtime controls remain to implement and test.

PASS: all 26 original meshes assigned exactly once; original world-space geometry preserved within 1 mm.

PASS: all materials assigned; controlling pivots and prefab root have unit scale.

UpperBody: (0.0000, 1.1386, -0.1047)

BoomPivot: (0.6496, 1.6429, 0.5208)

ArmPivot: (0.6496, 6.0600, 4.0479)

BucketPivot: (0.6496, 4.5648, 5.1238)

Boom uses the Axle_02 shaft line; Arm uses Axle_06; bucket uses Axle_09. Boom's two long mesh sections remain one group. Verify motion ranges and cylinder endpoints before adding to the scene.
