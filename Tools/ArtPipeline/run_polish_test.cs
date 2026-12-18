var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
var health = player.GetComponent<HealthComponent>();
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
foreach (var scroll in UnityEngine.Object.FindObjectsByType<AutoScrollCamera>(UnityEngine.FindObjectsSortMode.None)) scroll.enabled = false;
foreach (var hazard in UnityEngine.Object.FindObjectsByType<HazardZone>(UnityEngine.FindObjectsSortMode.None)) hazard.gameObject.SetActive(false);
foreach (var shooter in UnityEngine.Object.FindObjectsByType<ShooterAI>(UnityEngine.FindObjectsSortMode.None)) shooter.enabled = false;
foreach (var bullet in UnityEngine.Object.FindObjectsByType<Projectile>(UnityEngine.FindObjectsSortMode.None)) UnityEngine.Object.Destroy(bullet.gameObject);
UnityEngine.Camera.main.transform.position = new UnityEngine.Vector3(0, 4.8f, -10);
player.transform.position = new UnityEngine.Vector3(-6.6f, 2.55f, 0);
player.GetComponent<UnityEngine.Rigidbody2D>().linearVelocity = UnityEngine.Vector2.zero;
player.GetComponent<UnityEngine.Rigidbody2D>().bodyType = UnityEngine.RigidbodyType2D.Kinematic;
player.enabled = false;
GameManager.Instance.enabled = false;
typeof(HealthComponent).GetField("_health", flags).SetValue(health, health.MaxHealth);
typeof(HealthComponent).GetField("_isDead", flags).SetValue(health, false);
var ui = UnityEngine.Object.FindFirstObjectByType<UIController>();
ui.enabled = false;
ui.enabled = true;
health.TakeDamage(0);
UnityEngine.Time.timeScale = 1;
if (!UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Play Mode is required.");


if (health.Health < 3 || UnityEngine.Time.timeScale == 0) throw new System.Exception("Reset the safe runtime test first.");
var aim = player.GetComponent<WeaponAim>();
var body = player.GetComponentInChildren<UnityEngine.SpriteRenderer>();
var aimData = new UnityEditor.SerializedObject(aim);
body = (UnityEngine.SpriteRenderer)aimData.FindProperty("bodySprite").objectReferenceValue;

var facing = typeof(PlayerController).GetProperty("IsFacingLeft");
bool oldFacing = player.IsFacingLeft;
facing.SetValue(player, true);
aim.AimAt(player.transform.position + UnityEngine.Vector3.right * 8);
typeof(WeaponAim).GetMethod("LateUpdate", flags).Invoke(aim, null);
if (!body.flipX) throw new System.Exception("Left movement facing was overwritten by right aim.");
facing.SetValue(player, false);
aim.AimAt(player.transform.position + UnityEngine.Vector3.left * 8);
typeof(WeaponAim).GetMethod("LateUpdate", flags).Invoke(aim, null);
if (body.flipX) throw new System.Exception("Right movement facing was overwritten by left aim.");
facing.SetValue(player, oldFacing);
int aimCases = 0;
foreach (var actorAim in UnityEngine.Object.FindObjectsByType<WeaponAim>(UnityEngine.FindObjectsSortMode.None))
{
    var weapon = actorAim.GetComponent<ProjectileWeapon>();
    for (int i = 0; i < 8; i++)
    {
        float angle = i * UnityEngine.Mathf.PI / 4;
        var target = actorAim.transform.position + new UnityEngine.Vector3(UnityEngine.Mathf.Cos(angle), UnityEngine.Mathf.Sin(angle), 0) * 8;
        actorAim.AimAt(target);
        if (UnityEngine.Vector2.Angle(actorAim.Direction, (UnityEngine.Vector2)(target - weapon.FireOrigin)) > 0.1f)
            throw new System.Exception("Barrel direction mismatch at octant " + i);
        aimCases++;
    }
}
int before = health.Health;
health.TakeDamage(2);
var document = UnityEngine.Object.FindFirstObjectByType<UIController>().GetComponent<UnityEngine.UIElements.UIDocument>();
var root = document.rootVisualElement;
var healthLabel = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(root, "HealthLabel");
if (healthLabel.text != (before - 2) + " / " + health.MaxHealth) throw new System.Exception("HUD health binding failed.");
var segments = UnityEngine.UIElements.UQueryExtensions.Q(root, "HealthSegments");
int empty = 0;
foreach (var pip in segments.Children()) if (pip.ClassListContains("is-empty")) empty++;
if (empty != 4 || segments.childCount != 20) throw new System.Exception("HUD segmented health failed.");
if (UnityEngine.Resources.LoadAll<UnityEngine.AudioClip>("Audio/Game").Length != 15) throw new System.Exception("Missing sound clips.");
player.GetComponent<ProjectileWeapon>().Fire(UnityEngine.Vector2.right);
bool shotPlaying = false;
int ambience = 0;
foreach (var source in UnityEngine.Object.FindObjectsByType<UnityEngine.AudioSource>(UnityEngine.FindObjectsSortMode.None))
{
    if (source.isPlaying && source.clip != null && source.clip.name == "pistol") shotPlaying = true;
    if (source.isPlaying && source.loop) ambience++;
}
if (!shotPlaying || ambience != 2) throw new System.Exception("SFX / ambience playback failed.");
var props = UnityEngine.Object.FindObjectsByType<PropAnimation>(UnityEngine.FindObjectsSortMode.None);
var baseSprites = new System.Collections.Generic.Dictionary<PropAnimation, UnityEngine.Sprite>();
var positions = new System.Collections.Generic.Dictionary<PropAnimation, UnityEngine.Vector3>();
var effects = new System.Collections.Generic.Dictionary<PropAnimation, System.Collections.Generic.HashSet<int>>();
foreach (var prop in props)
{
    if (prop.GetComponent<UnityEngine.Animator>() != null) throw new System.Exception("Legacy sprite animator still present.");
    baseSprites[prop] = prop.GetComponent<UnityEngine.SpriteRenderer>().sprite;
    positions[prop] = prop.transform.position;
    if (prop.transform.Find("AnimatedEffect") != null) effects[prop] = new System.Collections.Generic.HashSet<int>();
}
float start = UnityEngine.Time.realtimeSinceStartup;
int startFrame = UnityEngine.Time.frameCount;
float startTime = UnityEngine.Time.time;
int samples = 0;
int failures = 0;
string reportPath = "ArtSource/StreetReaper/polish-validation.txt";
System.IO.File.WriteAllText(reportPath, "RUNNING\n");
UnityEditor.EditorApplication.CallbackFunction check = null;
check = () => {
    samples++;
    foreach (var prop in props)
    {
        if (prop == null) { failures++; continue; }
        if (prop.transform.position != positions[prop] || prop.GetComponent<UnityEngine.SpriteRenderer>().sprite != baseSprites[prop]) failures++;
        if (effects.TryGetValue(prop, out var seen)) seen.Add(prop.transform.Find("AnimatedEffect").GetComponent<UnityEngine.SpriteRenderer>().sprite.GetInstanceID());
    }
    if (UnityEngine.Time.realtimeSinceStartup - start < 2f) return;
    UnityEditor.EditorApplication.update -= check;
    int animated = 0;
    foreach (var pair in effects) if (pair.Value.Count > 1) animated++;
    bool ticking = UnityEngine.Time.frameCount > startFrame && UnityEngine.Time.time > startTime;
    bool pass = failures == 0 && animated == effects.Count && ticking;
    string report = (pass ? "PASS" : "FAIL") + ": Unity Play Mode regression checks\n";
    report += "Body/weapon facing: 2 opposing direction cases passed\n";
    report += "Aim direction: " + aimCases + " native transform cases passed\n";
    report += "Health HUD: 20 segments, 4 empty after 2 damage; text matches health\n";
    report += "Audio: 15 clips imported; pistol SFX and 2 ambience loops playing\n";
    report += "Props: " + props.Length + " bodies; " + samples + " samples; " + failures + " body/sprite changes; " + animated + "/" + effects.Count + " effects animated\n";
    report += "Player loop: " + (UnityEngine.Time.frameCount - startFrame) + " frames advanced\n";
    System.IO.File.WriteAllText(reportPath, report);
};
UnityEditor.EditorApplication.update += check;
return new { running = true, props = props.Length, aimCases, audioPlaying = shotPlaying, healthText = healthLabel.text };
