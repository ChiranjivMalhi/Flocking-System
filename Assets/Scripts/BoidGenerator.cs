using System.Linq;
using System.Security.Cryptography;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;
using static BoidGenerator;
using static UnityEditor.PlayerSettings;
using static UnityEditor.ShaderGraph.Internal.KeywordDependentCollection;

public class BoidGenerator : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    
    public int creatureCount = 1;
    public float maxSpeed = 5f;
    public float rotationSpeed = 1.0f;
    public Vector3 boundaryWalls = new Vector3(10f, 10f, 10f);

    public LayerMask obstacleMask;
    public float radius = 8.5f;

    public GameObject boidPrefab;
    public Material trail_material;

    public bool collisionAvoidance = true;
    public bool velocityMatching = true;
    public bool centering = true;
    public bool wander = true;
    public bool trail = true;

    public float ka = 10f;
    public float kv = 0.5f;
    public float kc = 0.35f;

    public float kphi = 0.5f;

    public float w1 = 5f;
    public float w2 = 0.5f;
    public float w3 = 0.4f;
    public float w4 = 1.0f;

    Vector3 targetPosition = Vector3.zero;

    public class Boid
    {
        public GameObject boidObject = null;
        
        public float cruiseSpeed;

        public Vector3 velocity;

        public int seed;

        public float bankAngle = 0f;

        public Vector3 obstacleAvoidDirection;
        
        public float randomMultiplier;

        public Boid(GameObject boid, float maxSpeed)
        {
            boidObject = boid;
            cruiseSpeed = maxSpeed * Random.Range(0.85f, 1.5f);
            velocity = boid.transform.forward * cruiseSpeed;
            seed = Random.Range(0, 1000);
            randomMultiplier = Random.Range(0.75f, 1.1f);
        }
    };


    Boid[] boids;

    private static readonly int CycleOffsetHash = Animator.StringToHash("CycleOffset");

    void Start()
    {
        boids = new Boid[creatureCount];

        for (int i = 0; i < creatureCount; i++)
        {

            GameObject boidObject = Instantiate(boidPrefab);
            boidObject.transform.position = boidObject.transform.position + Random.onUnitSphere * Random.Range(0.0f, 5.0f);
            boidObject.transform.SetParent(transform);

            Boid boid = new Boid(boidObject,maxSpeed);
            boids[i] = boid;

            Animator[] animators =  boidObject.GetComponentsInChildren<Animator>();

            float rand = Random.value;
            foreach(Animator animator in animators)
            {
                animator.SetFloat(CycleOffsetHash, rand);
            }
        }
      

    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position, boundaryWalls * 2f);
    }

// Update is called once per frame
void Update()
    {
        
        if (Input.GetKeyDown(KeyCode.Space))
        {
            float x = Random.Range(-boundaryWalls.x + 10f, boundaryWalls.x - 10f);
            float y = Random.Range(-boundaryWalls.y + 10f, boundaryWalls.y - 10f);
            float z = Random.Range(-boundaryWalls.z + 10f, boundaryWalls.z - 10f);

            targetPosition = new Vector3(x, y, z);
        }

        foreach (Boid boid in boids)
        {

            Transform t = boid.boidObject.transform;

            Vector3 toTarget = targetPosition - t.position;
            float distance = toTarget.magnitude;

            //Target Force
            float currentSpeed = boid.cruiseSpeed;
            Vector3 vel = toTarget.normalized;

            //Flocking
            Vector3 flockingForce = Flocking(boid);
            vel += flockingForce;
            
            //Handle Walls
            Vector3 wallForce = AvoidWall(t);
            vel +=  wallForce * 10f;

            //Smoothen the movement
            Vector3 dir = Vector3.Slerp(boid.velocity.normalized, vel.normalized, 4f * Time.deltaTime);
            
            //Obstacle Avoidance
            bool avoid = false;
            float avoidMultiplier = 1f;
            vel = AvoidObstacles(boid, dir, currentSpeed, ref avoid);
            if (avoid) avoidMultiplier = 2f; 
            
            //Move Velocity to the desired direction
            vel = Vector3.RotateTowards(t.forward, vel.normalized, rotationSpeed * boid.randomMultiplier * avoidMultiplier * Time.deltaTime, 0f);

            //Banking Angles
            Vector3 uz =  t.right;
            Vector3 at = (vel.normalized - t.forward) / Time.deltaTime;
            float phi = Mathf.Atan(kphi * Vector3.Dot(at, uz));
            float targetAngle = Mathf.Clamp(-phi * Mathf.Rad2Deg, -35f, 35f);
            
            boid.bankAngle = Mathf.MoveTowards(boid.bankAngle, targetAngle ,60f * Time.deltaTime);

            //Updates of velocity and postion
            boid.velocity = vel * currentSpeed;
            t.position +=  boid.velocity * Time.deltaTime;
            t.position = HandleWalls(t.position);
            
            Vector3 currUp = Quaternion.AngleAxis(-boid.bankAngle, t.forward) * t.up;
            Vector3 up = Vector3.Slerp(Vector3.up, currUp, Mathf.Abs(vel.normalized.y));
            t.rotation =  Quaternion.LookRotation(vel.normalized, up) * Quaternion.AngleAxis(boid.bankAngle, Vector3.forward);

            //trails
            if (trail)
            {
                leaveTrail(boid);
            }

        }
    }

    // Forces to avoid the wall
    Vector3 AvoidWall(Transform t)
    {
        float e = 5f;
        Vector3 result = Vector3.zero;
        
        float x_right = boundaryWalls.x - t.position.x;
        float x_left = boundaryWalls.x + t.position.x;
        float y_top = boundaryWalls.y - t.position.y;
        float y_bottom = boundaryWalls.y + t.position.y;
        float z_front = boundaryWalls.z - t.position.z;
        float z_back = boundaryWalls.z + t.position.z;

        if (x_right < e) result.x -= e - x_right;
        if (x_left < e) result.x += e - x_left;
        if (y_top < e) result.y -= e - y_top;
        if (y_bottom < e) result.y += e - y_bottom;
        if (z_front < e) result.z -= e - z_front;
        if (z_back < e) result.z += e - z_back;

        return result;
    }
    //Clamp the boid to the walls
    Vector3 HandleWalls(Vector3 pos)
    {
        pos.x = Mathf.Clamp(pos.x, -boundaryWalls.x, boundaryWalls.x);
        pos.y = Mathf.Clamp(pos.y, -boundaryWalls.y, boundaryWalls.y);
        pos.z = Mathf.Clamp(pos.z, -boundaryWalls.z, boundaryWalls.z);

        return pos;
    }

    //Main FLocking Function
    Vector3 Flocking(Boid i)
    {

        Transform t = i.boidObject.transform;

        Vector3 caForce = Vector3.zero;
        Vector3 vmForce = Vector3.zero;
        Vector3 cnForce = Vector3.zero;
        Vector3 wanderForce = Vector3.zero;

        foreach (Boid j in boids)
        {
            if (j.boidObject.transform == t) continue;

            Vector3 vec = j.boidObject.transform.position - t.position;

            if (vec.magnitude > radius) continue;

            //Collision Avoidance   
            if(collisionAvoidance) caForce -= ka  * Mathf.Clamp01(1f - vec.magnitude / 5f) * vec.normalized;

            //Velocity Matching
            if(velocityMatching) vmForce += kv * (j.velocity - i.velocity);

            //Centering
            if(centering) cnForce += kc * vec;

            //Wander
            if (wander)
            {
                //uses perlin noise to generate a wander force
                float sideways = Mathf.PerlinNoise(i.seed, Time.time * 0.5f) * 2f - 1f;
                float vertical = Mathf.PerlinNoise(i.seed + 100, Time.time * 0.5f) * 2f - 1f;
                wanderForce += t.right * sideways + t.up * vertical;
            }
        }

        Vector3 result = w1  * caForce + w2 * vmForce + w3 * cnForce + w4 * wanderForce;
        return result;
    }

    bool obstacleDetected(Transform t, Vector3 direction, float distance)
    {
        return Physics.SphereCast(t.position, 1f, direction.normalized, out _, distance, obstacleMask);
    }

    //Obstacle Avoidance
    Vector3 AvoidObstacles(Boid boid, Vector3 vel, float currentSpeed, ref bool avoid)
    {
        Transform t = boid.boidObject.transform;
        float lookAhead = Mathf.Max(3f, currentSpeed * 3f);
        
        if (!obstacleDetected(t, t.forward, lookAhead) && !obstacleDetected(t, vel, lookAhead))
        {
            boid.obstacleAvoidDirection = Vector3.zero;
            return vel;
        }

        avoid = true;

        if (boid.obstacleAvoidDirection != Vector3.zero)
        {
            return boid.obstacleAvoidDirection;
        }

        Vector3[] directions = { t.forward + t.right, t.forward - t.right,t.forward + t.up, t.forward - t.up};

        boid.obstacleAvoidDirection = Vector3.zero;
        float max = -100f;

        foreach (Vector3 direction in directions)
        {
            if (obstacleDetected(t, direction, lookAhead)) continue;

            if (Vector3.Dot(direction.normalized, vel.normalized) > max)
            {
                max = Vector3.Dot(direction.normalized, vel.normalized);
                boid.obstacleAvoidDirection = direction.normalized;
            }
        }

        if (boid.obstacleAvoidDirection == Vector3.zero) return t.right;

        return boid.obstacleAvoidDirection;
    }
    
    //Trail instantiation 
    void leaveTrail(Boid boid)
    {
        Transform t = boid.boidObject.transform;
        Vector3 position = t.position - t.forward * 0.5f;

        GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        puff.transform.position = position;
        puff.transform.localScale = Vector3.one * 3f;
        puff.GetComponent<Collider>().enabled = false;
        puff.GetComponent<Renderer>().material = trail_material;

        Destroy(puff, 1f);
    }

}
