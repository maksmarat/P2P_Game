using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using UnityEngine.SceneManagement;
using TMPro;
using Steamworks;

public class PlayerMovement : NetworkBehaviour
{
    [Header("Chat Settings")]
    public TMP_InputField PrefabChat;
    public TextMeshProUGUI Chat;
    public GameObject Chating;
    private bool enableChat = false;
    public bool prints = false;

    [Header("Transform Settings")]
    public float speed = 5f;                // �������� �������� ���������
    public float jumpForce = 8f;            // ���� ������

    public float smoothness = 1f;           // �������

    public LayerMask groundLayer;

    public Vector3 movement;

    [Header("Health Settings")]
    public float hpMax = 100;
    public float hp = 100;
    public int LifeCountMax = 1;
    public Slider healthPointsSlider;           //������ �� (UI)

    public TextMeshPro currentHPText;
    public NetworkVariable<int> LifeCount = new NetworkVariable<int>(
    4,
    NetworkVariableReadPermission.Everyone,
    NetworkVariableWritePermission.Owner // Только владелец может изменять
    );
    public NetworkVariable<float> currentHP = new NetworkVariable<float>(
    100f,
    NetworkVariableReadPermission.Everyone,
    NetworkVariableWritePermission.Owner // Только владелец может изменять
    );
    public NetworkVariable<float> currentArmor = new NetworkVariable<float>(
    100f,
    NetworkVariableReadPermission.Everyone,
    NetworkVariableWritePermission.Owner // Только владелец может изменять
    );

    [Header("Armor Settings")]
    public float armorMax = 50f;
    public float armor = 50f;
    public float armorRegeneration = 0.1f;
    public float armorRegenerationCd = 2f;
    public bool armorRegenerationStart = false;
    public Slider armorPointsSlider;

    [Header("Level Settings")]
    public int level = 1;
    public float levelPrevious = 0;
    public float levelExp = 1;
    public Image levelUp;
    public Text levelCurrent;
    public GameObject levelUpAura;
    public GameObject[] levelUpButtons;
    private int UpCount = 0;

    [Header("Cooldown of Buttons")]
    public Image[] CooldownImage;
    public float[] CooldownCount;
    public bool[] isCooldownEnd;

    [Header("Character Settings")]
    public GameObject[] classesBody;
    public GameObject[] classesHead;
    public int classNumber;
    public Transform body;
    public Transform head;
    public Transform rotationGameObject;
    public GameObject sphereShield;

    private Rigidbody rb;
    public Camera Camera;

    public bool isMoving = false;
    public bool isSphereShieldActive = false;

    public PlayerWeapon weapon;
    public PlayerMeleeWeapon meleeWeapon;
    public InventoryControl invControl;
    private bool invControlActive = false;

    [Header("Respawn Settings")]
    public float respawnCd = 2f;
    public float respawnCdRise = 3f;
    private PlayerDeath pd;

    public Vector3 respawnLocation;
    public bool isRespawn = false;

    public GameObject respawnImage;
    public TextMeshProUGUI respawnText;
    public GameObject blackScreen;

    [Header("PLAYER ID")]
    public NetworkVariable<ulong> PlayerId = new NetworkVariable<ulong>(
    0,
    NetworkVariableReadPermission.Everyone,
    NetworkVariableWritePermission.Server // Только владелец может изменять
    );

    public static ulong LocalPlayerId;

    private void Start()
    {
        pd = GetComponent<PlayerDeath>();
        rb = GetComponent<Rigidbody>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            LocalPlayerId = GetComponent<NetworkObject>().NetworkObjectId;

            SceneManager.activeSceneChanged += OnSceneLoaded;

            StartCoroutine(Set_Spawn());

            hp = hpMax;
            currentHP.Value = hp;

            Chating.SetActive(true);
            currentHPText.enabled = false;
            Camera.gameObject.transform.parent.gameObject.SetActive(true);
            //Cursor.lockState = CursorLockMode.Confined;
            StartCoroutine(Armor_Regeneration_Start());
        }

        currentHP.OnValueChanged += OnHPChanged;
        currentArmor.OnValueChanged += OnArmorChanged;
    }

    protected new void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnSceneLoaded;
        currentHP.OnValueChanged -= OnHPChanged;
        currentArmor.OnValueChanged -= OnArmorChanged;
    }

    void OnHPChanged(float oldHP, float newHP)
    {
        if (!IsOwner)
        {
            if (newHP < 10000)
                currentHPText.text = (newHP.ToString() + "\\" + currentArmor.Value.ToString());
        }
    }

    void OnArmorChanged(float oldArmor, float newArmor)
    {
        if (!IsOwner)
        {
            if (newArmor < 10000)
                currentHPText.text = (currentHP.Value.ToString() + "\\" + newArmor.ToString());
        }
    }

    private void OnSceneLoaded(Scene scene, Scene scene2)
    {
        if (scene2.buildIndex == 2 && !invControlActive)
        {
            LifeCount.Value = LifeCountMax;

            transform.position = respawnLocation;
            ChangeSkin();
            invControlActive = true;
            invControl.enabled = true;
            invControl.generalInformation.SetActive(true);
            weapon.enabled = true;
            StartCoroutine(UnLockCamera());
        }
    }

    private void FixedUpdate()
    {
        if (!IsOwner) return;

        if (Input.GetKeyDown(KeyCode.G))
        {
            hp = 0;
        }
        //��������� ������
        levelUp.fillAmount = levelPrevious / levelExp;
        currentHP.Value = (int)(hp + 0.9f);
        currentArmor.Value = (int)armor;

        if (levelPrevious >= levelExp)
        {
            level += 1;

            levelCurrent.text = level.ToString();
            levelPrevious -= levelExp;
            levelExp += 0.2f;
            GetComponent<PlayerStatsTracker>().stats.player_lvl = level;
            SpawnAura(transform.position);
        }

        //�������� ������
        if ((transform.position.y < -3 && !isRespawn) || (hp < 0.1 && !isRespawn))
        {
            currentHP.Value = 0;
            hp = 0;
            pd.ClearVariables();
            pd.DPRcoroutine = StartCoroutine(pd.PlayerRespawn());

            string steamName = SteamClient.Name + ": Я умер(";

            if (LifeCount.Value <= 0)
                steamName = SteamClient.Name + ": Дальше сам";

            MessageServerRpc(steamName);
        }

        //���������� ������
        healthPointsSlider.value = hp / hpMax;
        armorPointsSlider.value = armor / armorMax;

        //�������� wasd (������)
        float moveHorizontal = Input.GetAxis("Horizontal");
        float moveVertical = Input.GetAxis("Vertical");

        if ((moveHorizontal != 0 || moveVertical != 0) && !prints)
        {
            isMoving = false;
            movement = new Vector3(moveHorizontal, 0.0f, moveVertical).normalized;
            movement = transform.TransformDirection(movement) * speed;
            movement.y = 0;
            rb.linearDamping = speed / 2f;
            rb.linearVelocity = movement;
        }


        if (isMoving)
        {
            rb.linearVelocity = new Vector3(movement.x, rb.linearVelocity.y, movement.z);
            rb.linearDamping = speed;
        }

        if (movement.magnitude > 0.3f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(movement);

            body.rotation = Quaternion.Lerp(body.rotation, targetRotation, Time.deltaTime * smoothness);
            body.eulerAngles = new Vector3(0, body.eulerAngles.y, 0);
            head.rotation = Quaternion.Lerp(head.rotation, targetRotation, Time.deltaTime * smoothness);
            head.eulerAngles = new Vector3(0, head.eulerAngles.y, 0);
        }

        if (Camera.main != null && Camera.main.isActiveAndEnabled)
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            Plane groundPlane = new Plane(Vector3.up, rotationGameObject.position);

            if (groundPlane.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                Vector3 direction = hitPoint - rotationGameObject.position;
                direction.y = 0f; // игнорируем высоту

                if (direction != Vector3.zero)
                {
                    Quaternion lookRotation = Quaternion.LookRotation(direction);
                    rotationGameObject.rotation = Quaternion.Slerp(rotationGameObject.rotation, lookRotation, Time.deltaTime * 5f);
                }
            }
        }
    }

    

    void Update()
    {
        if (!IsOwner) return;
        if (Input.GetKeyDown(KeyCode.F11)) 
        {
            Screen.fullScreen = !Screen.fullScreen;
        }

        if (Input.GetKeyDown(KeyCode.Space) && isCooldownEnd[0] && !prints)
        {
            StartCoroutine(IsBoost_Cooldown());
        }
        
        /*RaycastHit hit;

        if (Input.GetKey(KeyCode.Mouse1) && !prints)
        {
            Ray ray = Camera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out hit, Mathf.Infinity, groundLayer))
            {
                MoveTo(hit.point);
            }
        }*/

        if (Input.GetKeyDown(KeyCode.Return))
        {
            if (enableChat == false)
            {
                PrefabChat.gameObject.SetActive(true);
                enableChat = true;
            }
            else
            {
                if (PrefabChat.text != "")
                {
                    string steamName = SteamClient.Name + ": " + PrefabChat.text;

                    MessageServerRpc(steamName);
                    PrefabChat.text = "";
                }
                else
                {
                    PrefabChat.gameObject.SetActive(false);
                    enableChat = false;
                }
            }
        }

        if (PrefabChat.isFocused)
        {
            prints = true;
            GameObject.FindGameObjectWithTag("Chat").GetComponent<ChatSettings>().CloseChat();
        }
        else
            prints = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("EnemyMeleeTypeWeapon"))
        {
            float damage = other.GetComponent<EnemyMeleeWeapon>().damage.Value;
            armor -= damage;
            GetComponent<PlayerStatsTracker>().AddDamageTaken(damage);
            if (armor < 0)
            {
                hp += armor;
                armor = 0;
            }
        }
    }

    /*public void ChangeCollider()
    {
        BoxCollider bc = GetComponent<BoxCollider>();
        Vector3 center, size;
        switch (classNumber)
        {
            case 0:
                center = new Vector3(0, -0.1f, 0);
                size = new Vector3(1, 2.2f, 1);
                break;
            case 1:
                center = new Vector3(0, -0.1f, 0);
                size = new Vector3(2, 2.2f, 2.69f);
                break;
            default:
                center = new Vector3(0, -0.1f, 0);
                size = new Vector3(1, 2.2f, 1);
                break;
        }

        bc.center = center;
        bc.size = size;
    }*/
    [Rpc(SendTo.Everyone)]
    public void AnotherPlayerReviveRpc(ulong anotherPlayerId)
    {
        foreach(PlayerMovement pm in FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
        {
            if (pm.GetComponent<NetworkObject>().NetworkObjectId == anotherPlayerId)
            {
                pm.hp = 999;
                pm.isRespawn = false;
                pm.pd.DeathPlayerRespawn();
            }
        }
    }
    //изменения игрока в зависимости от класса (не боевые способности, хп, щиты, скорость)
    public void ChangeSkin()
    {
        if (!IsLocalPlayer) { return; }

        for (int i = 0; i < classesBody.Length; i++)
        {
            if (classesBody[i].activeSelf)
            {
                body = classesBody[i].transform;
                switch (i)
                {
                    case 0:
                        speed = 6f;
                        hpMax = 5;
                        hp = 5;
                        armorMax = 15;
                        armor = 15;
                        break;
                    case 1:
                        speed = 4f;
                        hpMax = 7;
                        hp = 7;
                        armorMax = 25;
                        armor = 25;
                        break;
                    case 2:
                        speed = 8f;
                        hpMax = 4;
                        hp = 4;
                        armorMax = 10;
                        armor = 10;
                        break;
                    case 3:
                        speed = 5.5f;
                        hpMax = 6;
                        hp = 6;
                        armorMax = 18;
                        armor = 18;
                        break;
                    default:
                        i = classesBody.Length - 1;
                        break;
                }
                break;
            }
        }

        for (int i = 0; i < classesHead.Length; i++)
        {
            if (classesHead[i].activeSelf)
            {
                classNumber = i;
                head = classesHead[i].transform;
                switch (i)
                {
                    case 0:
                        armorRegeneration = 0.15f;
                        CooldownCount[1] = 5f;
                        CooldownCount[2] = 50f;
                        GetComponent<ClassBase>().enabled = true;
                        break;
                    case 1:
                        armorRegeneration = 0.1f;
                        break;
                    case 2:
                        CooldownCount[1] = 12f;
                        CooldownCount[2] = 100f;
                        GetComponent<ClassTeleport>().enabled = true;
                        armorRegeneration = 0.1f;
                        break;
                    case 3:
                        armorRegeneration = 0.1f;
                        break;
                    default:
                        i = classesHead.Length - 1;
                        break;
                }

                break;
            }
        }
    }
    //level info
    public void SpawnAura(Vector3 position)
    {
        Instantiate(levelUpAura, position, Quaternion.identity);

        UpCount++;

        foreach (var button in levelUpButtons)
        {
            button.SetActive(true);
            if (UpCount > 1)
            {
                button.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = UpCount.ToString();
            }
            else
                button.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = "";
        }
    }

    public void LevelUpStrength_Agility_Intelligence(int number)
    {
        UpCount--;

        switch (number)
        {
            case 0:
                hp += hpMax * 0.05f;
                hpMax *= 1.05f;
                weapon.bulletDamage *= 1.15f;
                weapon.MeleeDamage *= 1.15f;
                break;

            case 1:
                if (speed < 40) speed *= 1.03f;
                weapon.cooldownFireScale *= 1.04f;
                break;

            case 2:
                armor += armorMax * 0.1f;
                armorMax *= 1.1f;
                for (int i = 0; i < CooldownCount.Length; i++)
                {
                    CooldownCount[i] /= 1.02f;
                }
                break;
        }

        foreach (var button in levelUpButtons)
        {
            if (UpCount <= 0) button.SetActive(false);
            if (UpCount > 1)
            {
                button.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = UpCount.ToString();
            }
            else
                button.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = "";
        }
    }

    [ServerRpc]
    void MessageServerRpc(string message)
    {
        MessageClientRpc(message);
    }

    [ClientRpc]
    void MessageClientRpc(string message)
    {
        GameObject.FindGameObjectWithTag("Chat").GetComponent<TextMeshProUGUI>().text += "\n" + message;
        GameObject.FindGameObjectWithTag("Chat").GetComponent<ChatSettings>().CloseChat();
    }

    IEnumerator IsBoost_Cooldown()
    {
        isCooldownEnd[0] = false;

        float temp_speed = speed;
        speed *= 4;

        float elapsed = 0.2f;

        while (elapsed > 0)
        {
            elapsed -= Time.deltaTime;
            CooldownImage[0].fillAmount = Mathf.Clamp01(elapsed / 0.2f);
            yield return null;
        }

        speed = (speed / 4) + ((speed / 4) - temp_speed);
        elapsed = 0;

        while (elapsed < CooldownCount[0])
        {
            elapsed += Time.deltaTime;
            CooldownImage[0].fillAmount = Mathf.Clamp01(elapsed / CooldownCount[0]);
            yield return null;
        }

        isCooldownEnd[0] = true;
    }    

    IEnumerator Set_Spawn()
    {
        GetComponent<Rigidbody>().useGravity = false;
        transform.position = new Vector3(100, 200, 100);

        yield return new WaitForSeconds(0.5f);
        transform.position = Vector3.zero;
        transform.position += new Vector3(2, 0, 2) * ((int)PlayerId.Value - 4);
        respawnLocation = transform.position;
        GetComponent<Rigidbody>().useGravity = true;
    }

    public IEnumerator ActiveSphereShield(float timer)
    {
        isSphereShieldActive = true;
        float startTime = Time.time;

        float tempArmor = armor;
        float tempHp = hp;

        ShowSphereShieldRpc(isSphereShieldActive);

        while (Time.time - startTime < timer)
        {
            if (armor < tempArmor || hp < tempHp)
            {
                float absorbed = (tempArmor - armor) + (tempHp - hp);
                GetComponent<PlayerStatsTracker>().AddDamageAbsorbed(absorbed);

                armor = tempArmor;
                hp = tempHp;
            }

            if (armor > tempArmor)
                tempArmor = Mathf.Min(armor, armorMax);

            if (hp > tempHp)
                tempHp = Mathf.Min(hp, hpMax);

            yield return null;
        }

        isSphereShieldActive = false;
        ShowSphereShieldRpc(isSphereShieldActive);
    }


    [Rpc(SendTo.Everyone)]
    private void ShowSphereShieldRpc(bool isActive)
    {
        sphereShield.SetActive(isActive);
    }

    IEnumerator Armor_Regeneration_Start()
    {
        if (armor < armorMax && !armorRegenerationStart)
        {
            float temp_armor = armor;
            armorRegenerationStart = true;

            for (float i = 0; i < armorRegenerationCd; i += 0.1f)
            {
                if (temp_armor > armor) 
                {
                    armorRegenerationStart = false;
                    break; 
                }
                yield return new WaitForSeconds(0.1f);
            }

            if (armorRegenerationStart)
                StartCoroutine(Armor_Regeneration());
        }
        else
            yield return new WaitForSeconds(2f);
        
        StartCoroutine(Armor_Regeneration_Start());
    }

    IEnumerator Armor_Regeneration()
    {
        while (armor < armorMax && armorRegenerationStart)
        {
            if (hp <= 0.01f) { break; }

            armor += armorRegeneration;
            GetComponent<PlayerStatsTracker>().AddHealingDone(armorRegeneration);
            float temp_armor = armor;
            yield return new WaitForSeconds(0.1f);
            if (temp_armor != armor)
                armorRegenerationStart = false;
        }

        if (armor > armorMax) { armor = armorMax; }

        armorRegenerationStart = false;
    }

    IEnumerator UnLockCamera()
    {
        yield return new WaitForSeconds(0.2f);

        Camera.transform.parent.parent = null;
    }
}