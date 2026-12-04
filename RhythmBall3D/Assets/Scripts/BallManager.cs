using UnityEngine;
using UnityEngine.InputSystem;

public class BallManager : MonoBehaviour
{
    // ボールが軌道を1周するのにかかる秒数です。
    // 数字を小さくすると、ボールは速く回ります。
    public float secondsPerLap = 2.4f;

    // 軌道の向きが回転する速さです。これが歳差運動の速さになります。
    public float precessionSpeed = 25f;

    // ゲーム開始から何秒たったかを記録します。
    private float elapsedTime;

    // ボールの軌道上の角度です。角度は度で表し、1周すると360度増えます。
    // 最初は180度にして、ボールをターゲットの反対側からスタートさせます。
    private float orbitAngle = 180f;

    // プレイヤーの得点と、連続で成功した回数です。
    private int score;
    private int combo;

    // 何周目の判定を終えたか記録します。同じ周で何度も加点しないために使います。
    // -1は、まだ判定した周がないという意味です。
    private int judgedLap = -1;

    // 画面に出す「Perfect!」や「Miss!」などのメッセージです。
    private string message = "Get ready...";

    // ゲーム中に動かすボール、ターゲット、軌道の線です。
    private Transform ball;
    private Transform target;
    private LineRenderer orbitLine;

    // ボールの色を変えるためのMaterial（見た目の設定）です。
    private Material ballMaterial;

    // 画面に文字を描くときの設定です。最初の表示時に作ります。
    private GUIStyle titleStyle;
    private GUIStyle textStyle;

    // Startは、ゲーム開始時に1回だけ呼ばれるUnityのメソッドです。
    void Start()
    {
        // 球や床などを作り、カメラを見やすい位置に動かします。
        CreateGameObjects();
        SetUpCamera();
    }

    // Updateは、画面が更新されるたびに何度も呼ばれます。
    void Update()
    {
        // 前のフレームから今回までの時間を足します。
        elapsedTime += Time.deltaTime;

        // 0秒以下で割り算しないように、周回時間は最低0.1秒にします。
        float lapDuration = Mathf.Max(secondsPerLap, 0.1f);

        // 1秒あたりに進む角度を計算し、時間に合わせてボールを進めます。
        orbitAngle += 360f / lapDuration * Time.deltaTime;

        // 動き、キー入力、ミスの順に毎フレーム確認します。
        UpdateOrbitingObjects();
        CheckForInput();
        CheckForMiss();
    }

    // ゲームに必要な3Dオブジェクトを、プログラムから作ります。
    void CreateGameObjects()
    {
        // 中央に置く黄色い球です。
        GameObject center = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        center.name = "Center";
        center.transform.position = Vector3.zero;
        center.transform.localScale = Vector3.one * 0.8f;
        SetColor(center, new Color(1f, 0.72f, 0.2f));

        // プレイヤーがタイミングを合わせる青いボールです。
        GameObject spinningBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        spinningBall.name = "Orbiting Ball";
        spinningBall.transform.localScale = Vector3.one * 0.55f;
        ball = spinningBall.transform;
        ballMaterial = spinningBall.GetComponent<Renderer>().material;
        ballMaterial.color = new Color(0.2f, 0.85f, 1f);

        // ボールがここを通るときに押せば成功、という赤いターゲットです。
        GameObject targetObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        targetObject.name = "Beat Target";
        targetObject.transform.localScale = Vector3.one * 0.85f;
        target = targetObject.transform;
        SetColor(targetObject, new Color(1f, 0.3f, 0.45f));

        // 歳差運動の軸が見えるように、中央に細い円柱を置きます。
        GameObject axis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        axis.name = "Precession Axis";
        axis.transform.position = Vector3.zero;
        axis.transform.localScale = new Vector3(0.08f, 1.6f, 0.08f);
        SetColor(axis, new Color(0.65f, 0.65f, 0.75f));

        // オブジェクトが見やすいよう、下に暗い色の床を置きます。
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.position = new Vector3(0f, -2.2f, 0f);
        floor.transform.localScale = Vector3.one * 1.2f;
        SetColor(floor, new Color(0.08f, 0.1f, 0.16f));

        // LineRendererを使って、ボールが通る軌道を線で表示します。
        GameObject lineObject = new GameObject("Orbit Path");
        orbitLine = lineObject.AddComponent<LineRenderer>();
        orbitLine.positionCount = 101; // 円周を101個の点で表します。
        orbitLine.loop = true; // 最後の点と最初の点をつないで円にします。
        orbitLine.useWorldSpace = true; // 点の位置をシーン全体の座標で指定します。
        orbitLine.startWidth = 0.035f;
        orbitLine.endWidth = 0.035f;
        // 線を表示するための基本的なマテリアルを設定します。
        orbitLine.material = new Material(Shader.Find("Sprites/Default"));
        orbitLine.startColor = new Color(0.35f, 0.5f, 0.7f);
        orbitLine.endColor = orbitLine.startColor;
    }

    // カメラを斜め上から中央に向けます。
    void SetUpCamera()
    {
        Camera gameCamera = Camera.main;
        if (gameCamera != null)
        {
            gameCamera.transform.position = new Vector3(0f, 5f, -11f);
            gameCamera.transform.LookAt(Vector3.zero);
        }
    }

    // 渡されたGameObjectの色を変更する共通処理です。
    void SetColor(GameObject item, Color color)
    {
        Renderer itemRenderer = item.GetComponent<Renderer>();
        itemRenderer.material.color = color;
    }

    // 歳差運動に合わせて、ボール・ターゲット・軌道の位置を更新します。
    void UpdateOrbitingObjects()
    {
        // 時間に速さを掛け、軌道全体が回った角度を作ります。
        float precessionAngle = elapsedTime * precessionSpeed;

        // ボール自身が軌道を進んだ角度です。
        float spinAngle = orbitAngle;

        // Quaternion.Eulerは、指定した角度の回転を表す値を作ります。
        // precessionは軌道全体の回転、tiltは軌道の傾きを表します。
        Quaternion precession = Quaternion.Euler(0f, precessionAngle, 0f);
        Quaternion tilt = Quaternion.Euler(25f, 0f, 0f);

        // Vector3.backはZ軸の後ろ向きです。
        // そこから傾きと歳差運動の回転を加え、ターゲットの位置を決めます。
        Vector3 startPoint = precession * tilt * Vector3.back * 3.2f;
        target.position = startPoint;

        // ボールの角度を回転に変えて、ターゲットと同じ軌道上を移動させます。
        Quaternion spin = Quaternion.Euler(0f, spinAngle, 0f);
        ball.position = precession * spin * tilt * Vector3.back * 3.2f;

        // 円周上の点を少しずつ計算し、それらを線でつないで軌道にします。
        for (int i = 0; i < orbitLine.positionCount; i++)
        {
            // 0から360度までを、点の数に合わせて分けます。
            float angle = i * 360f / (orbitLine.positionCount - 1);
            Quaternion pointRotation = Quaternion.Euler(0f, angle, 0f);
            Vector3 point = precession * pointRotation * tilt * Vector3.back * 3.2f;
            orbitLine.SetPosition(i, point);
        }

        // ボール自身もY軸を中心に回し、球が回転しているように見せます。
        ball.Rotate(Vector3.up * 180f * Time.deltaTime);
    }

    // スペースキーまたはマウスクリックを調べ、タイミングを判定します。
    void CheckForInput()
    {
        // 今のフレームで入力があったかどうかを記録します。
        bool pressed = false;

        // Keyboard.currentがnullでないことを確かめてから、スペースキーを調べます。
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            pressed = true;
        }

        // マウスの左ボタンも、スペースキーと同じ入力として使えます。
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pressed = true;
        }

        // 入力がなければ、このメソッドの残りの処理はしません。
        if (!pressed)
        {
            return;
        }

        // % 360で、何周目でも「今の1周の中で何度か」を求めます。
        float angleInLap = orbitAngle % 360f;

        // 0度の前後16度以内を、ターゲットに重なる成功タイミングにします。
        if (angleInLap < 16f || angleInLap > 344f)
        {
            // 360度で割った整数部分が、現在の周回番号です。
            int currentLap = Mathf.FloorToInt(orbitAngle / 360f);

            // この周回をまだ判定していない場合だけ得点を加えます。
            if (judgedLap != currentLap)
            {
                score += 100;
                combo++;
                judgedLap = currentLap;
                message = "Perfect!";
                ballMaterial.color = Color.white;
            }
        }
        else
        {
            // ターゲットから離れたタイミングで押した場合は得点しません。
            message = "Wait for the target!";
        }
    }

    // ターゲットを通り過ぎたのに入力がなければ、ミスにします。
    void CheckForMiss()
    {
        float angleInLap = orbitAngle % 360f;
        int currentLap = Mathf.FloorToInt(orbitAngle / 360f);

        // 16度を過ぎて半周（180度）するまでの間に、
        // この周回をまだ判定していなければ、押し忘れたと判断します。
        if (angleInLap > 16f && angleInLap < 180f && judgedLap != currentLap)
        {
            combo = 0;
            judgedLap = currentLap;
            message = "Miss!";
            ballMaterial.color = new Color(0.2f, 0.85f, 1f);
        }
        // 半周を過ぎたら、次の判定に向けてボールの色を元に戻します。
        else if (angleInLap >= 180f)
        {
            ballMaterial.color = new Color(0.2f, 0.85f, 1f);
        }
    }

    // OnGUIは画面に文字や簡単なUIを描くUnityのメソッドです。
    void OnGUI()
    {
        // 文字の見た目は毎フレーム作り直さず、最初の1回だけ準備します。
        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 30;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = Color.white;

            textStyle = new GUIStyle(GUI.skin.label);
            textStyle.fontSize = 20;
            textStyle.normal.textColor = Color.white;
        }

        // 画面上にタイトル、得点、メッセージ、操作方法を表示します。
        GUI.Label(new Rect(20, 15, 400, 45), "PRECESSION BEAT", titleStyle);
        GUI.Label(new Rect(20, 65, 300, 30), "Score: " + score + "    Combo: " + combo, textStyle);
        GUI.Label(new Rect(20, 100, 400, 30), message, textStyle);
        GUI.Label(new Rect(20, Screen.height - 45, 500, 30), "Press SPACE or click when the ball reaches the red target.", textStyle);
    }
}
