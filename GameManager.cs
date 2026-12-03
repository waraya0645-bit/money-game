using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.IO;
using System.Text;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class GameManager : MonoBehaviour
{
    // =========================================================
    // 基本データ
    // =========================================================

    private string selected;
    private int score = -1000000;
    private int round = 1;
    private bool isPreQuestionPhase = true;
    private int preQuestionIndex = 0;
    private const int PreQuestionCount = 3;

    [Header("追加問題を出題するか")]
    [SerializeField] private bool showPreQuestions = true;

    [Header("開始前の追加3問")]
    // Inspectorが空欄の場合に使う、コード内の初期問題文
    private static readonly string[] defaultPreQuestionTextsA =
    {
        "追加問題1 A", "追加問題2 A", "追加問題3 A"
    };
    private static readonly string[] defaultPreQuestionTextsB =
    {
        "追加問題1 B", "追加問題2 B", "追加問題3 B"
    };

    [SerializeField] private string[] preQuestionTextsA = { "追加問題1 A", "追加問題2 A", "追加問題3 A" };
    [SerializeField] private string[] preQuestionTextsB = { "追加問題1 B", "追加問題2 B", "追加問題3 B" };
    [SerializeField] private int[] preQuestionMethodsA = { 0, 0, 0 };
    [SerializeField] private int[] preQuestionMethodsB = { 0, 0, 0 };
    [SerializeField] private int[,] preQuestionProbabilitiesA = { { 50, 50, 0 }, { 50, 50, 0 }, { 50, 50, 0 } };
    [SerializeField] private int[,] preQuestionProbabilitiesB = { { 50, 50, 0 }, { 50, 50, 0 }, { 50, 50, 0 } };
    [SerializeField] private int[,] preQuestionRewardsA = { { 0, 0, 0 }, { 0, 0, 0 }, { 0, 0, 0 } };
    [SerializeField] private int[,] preQuestionRewardsB = { { 0, 0, 0 }, { 0, 0, 0 }, { 0, 0, 0 } };

    [Header("所持金に応じた背景")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Sprite nonNegativeMoneyBackground;
    [SerializeField] private Sprite negativeMoneyBackground;
    private bool isShowingAnswerResult = false;

    // デバッグモード
    private bool debugMode = false;
    private bool debugTimerPaused = false;

    // クエスチョンテキストの表示形式
    // 0：あと〇日、1：〇問目
    // タイトルへ戻っても選択した形式を保持する
    private int questionTextDisplayMode = 0;

    // 隠しコマンドの入力状態
    private int debugSequenceIndex = 0;
    private float debugSequenceStartTime = 0f;
    private const float debugSequenceTimeLimit = 3f;

    private readonly KeyCode[] debugToggleSequence =
    {
        KeyCode.UpArrow,
        KeyCode.UpArrow,
        KeyCode.DownArrow,
        KeyCode.DownArrow,
        KeyCode.LeftArrow,
        KeyCode.RightArrow,
        KeyCode.LeftArrow,
        KeyCode.RightArrow,
        KeyCode.B,
        KeyCode.A
    };
    private float questionTimeRemaining = 20f;
    private Rect debugWindowRect = new Rect(20f, 20f, 540f, 650f);
    private Vector2 debugScrollPosition;
    private int debugSelectedQuestion;
    private int debugSelectedChoice;
    private int debugCalculationMethodIndex;
    private string[] debugProbabilityInputs = new string[3];
    private string[] debugRewardInputs = new string[3];
    private string debugCustomTextInput = "";
    private string debugValidationMessage = "";
    private string debugSavedFilePath = "";

    private int[] valuesA = { 0, 0, 1, 1, 0, 1, 0, 0, 0, 0 };
    private int[] valuesB = { 1, 1, 0, 0, 1, 0, 1, 1, 1, 0 };

    private int[] selectedValues = new int[10];
    private string[] selectedChoices = new string[10];
    private int[] moneyAtChoice = new int[10];
    private int[] moneyAfterChoice = new int[10];

    // 問題文の個別上書き。
    // 空欄なら、計算方法・確率・報酬額から説明文を自動生成する。
    [SerializeField] private string[] customQuestionTextsA = new string[10];
    [SerializeField] private string[] customQuestionTextsB = new string[10];

    // =========================================================
    // 計算方法
    // =========================================================

    private enum ScoreCalculationMethod
    {
        AddReward,              // outcomeMoneyをそのまま加算
        AddCurrentScore,        // 現在の所持金×倍率を加算
        AddRewardEveryAnswer    // この問題では継続報酬だけを加算し、以降も継続
    }

    private int recurringBonusPerAnswer = 0;

    // Aを選んだときの計算方法
    private ScoreCalculationMethod[] scoreCalculationMethodsA =
    {
        ScoreCalculationMethod.AddReward,
        ScoreCalculationMethod.AddRewardEveryAnswer,
        ScoreCalculationMethod.AddCurrentScore,
        ScoreCalculationMethod.AddReward,
        ScoreCalculationMethod.AddReward,
        ScoreCalculationMethod.AddRewardEveryAnswer,
        ScoreCalculationMethod.AddReward,
        ScoreCalculationMethod.AddReward,
        ScoreCalculationMethod.AddReward,
        ScoreCalculationMethod.AddReward
    };

    // Bを選んだときの計算方法
    private ScoreCalculationMethod[] scoreCalculationMethodsB =
    {
        ScoreCalculationMethod.AddReward,
        ScoreCalculationMethod.AddRewardEveryAnswer,
        ScoreCalculationMethod.AddReward,
        ScoreCalculationMethod.AddReward,
        ScoreCalculationMethod.AddReward,
        ScoreCalculationMethod.AddReward,
        ScoreCalculationMethod.AddReward,
        ScoreCalculationMethod.AddReward,
        ScoreCalculationMethod.AddReward,
        ScoreCalculationMethod.AddReward
    };

    // =========================================================
    // 確率と獲得金額
    // 各行は問題番号、各列は結果1・結果2・結果3
    // =========================================================

    private int[,] probabilitiesA =
    {
        { 90, 10, 0 },
        { 80, 20, 0 },
        { 10, 20, 70 },
        { 1, 98, 1 },
        { 80, 20, 0 },
        { 40, 60, 0 },
        { 10, 90, 0 },
        { 50, 50, 0 },
        { 100, 0, 0 },
        { 50, 50, 0 }
    };

    private int[,] outcomeMoneyA =
    {
        { 50000, 0, 0 },
        { 20000, -20000, 0 },
        { -50, 100, 0 },
        { 10000000, 0, -10000000 },
        { 30000, 0, 0 },
        { 40000, -40000, 0 },
        { 0, 50000, 0 },
        { 10000, -50000, 0 },
        { -50000, 9, 0 },
        { 100000, 10, 0 }
    };

    private int[,] probabilitiesB =
    {
        { 45, 55, 0 },
        { 30, 70, 0 },
        { 70, 30, 0 },
        { 50, 50, 0 },
        { 40, 60, 0 },
        { 70, 30, 0 },
        { 55, 45, 0 },
        { 25, 75, 0 },
        { 50, 50, 0 },
        { 50, 50, 0 }
    };

    private int[,] outcomeMoneyB =
    {
        { 100000, -50000, 0 },
        { 50000, -50000, 0 },
        { 50000, 0, 0 },
        { 200000, 0, 0 },
        { 50000, 0, 0 },
        { 100000, 0, 0 },
        { 500000, 100000, 0 },
        { 300000, -150000, 0 },
        { -100000, 0, 0 },
        { 100000, 0, 0 }
    };

    // =========================================================
    // UI参照
    // =========================================================

    public Text leftButtonText;
    public Text rightButtonText;
    public Text answerResultText;
    public Text moneyText;
    public Text questionText;
    public Text gameEndText;
    public Text resultMoneyText;
    public Text resultTendencyText;

    public Image tendencyImage;
    public Text tendencyDescriptionText;
    public Sprite[] tendencyImages = new Sprite[5];

    public GameObject resultPanel;
    public Text resultDetailText;
    public GameObject detailButton;
    public Text detailButtonText;
    public GameObject returnToTitleButton;
    public Text questionTimerText;

    public GameObject titlePanel;
    public GameObject gameplayPanel;
    public GameObject moneyPanel;
    public GameObject questionPanel;
    public GameObject questionTextObject;
    public GameObject leftButton;
    public GameObject rightButton;
    public GameObject answerResultPanel;

    // 回答後、MoneyPanelとAnswerResultPanel以外を暗くする半透明パネル
    public GameObject dimOverlay;

    // =========================================================
    // ステート管理
    // =========================================================

    private enum GameState
    {
        Title,
        Question,
        MoneyAnimating,
        Ending,
        AnswerResult,
        FinalResult,
        Detail
    }

    private GameState currentState = GameState.Title;

    // 選択肢ボタンの元の色を保存
    private Color leftButtonOriginalColor = Color.white;
    private Color rightButtonOriginalColor = Color.white;

    // 報酬の判定結果に使う色（Inspectorから変更可能）
    [Header("報酬判定の色")]
    [SerializeField] private Color positiveRewardColor = Color.green;
    [SerializeField] private Color negativeRewardColor = Color.red;
    [SerializeField] private Color zeroRewardColor = Color.gray;

    // A/Bボタンの押下可否を切り替える
    private void SetChoiceButtonsInteractable(bool interactable)
    {
        if (leftButton != null)
        {
            Button button = leftButton.GetComponent<Button>();
            if (button == null)
                button = leftButton.GetComponentInChildren<Button>();

            if (button != null)
            {
                ColorBlock colors = button.colors;
                colors.disabledColor = colors.normalColor;
                button.colors = colors;
                button.interactable = interactable;
            }
        }

        if (rightButton != null)
        {
            Button button = rightButton.GetComponent<Button>();
            if (button == null)
                button = rightButton.GetComponentInChildren<Button>();

            if (button != null)
            {
                ColorBlock colors = button.colors;
                colors.disabledColor = colors.normalColor;
                button.colors = colors;
                button.interactable = interactable;
            }
        }
    }

    // 選択肢ボタンの色を保存する
    private void CacheChoiceButtonColors()
    {
        Button left = GetChoiceButton(leftButton);
        Button right = GetChoiceButton(rightButton);

        if (left != null && left.targetGraphic != null)
            leftButtonOriginalColor = left.targetGraphic.color;

        if (right != null && right.targetGraphic != null)
            rightButtonOriginalColor = right.targetGraphic.color;
    }

    private Button GetChoiceButton(GameObject choiceObject)
    {
        if (choiceObject == null)
            return null;

        Button button = choiceObject.GetComponent<Button>();
        if (button == null)
            button = choiceObject.GetComponentInChildren<Button>();

        return button;
    }

    // 報酬の判定値に応じて、選択したボタンの色を変える
    private void SetSelectedChoiceColor(bool isA, int judgmentValue)
    {
        Button button = GetChoiceButton(isA ? leftButton : rightButton);
        if (button == null || button.targetGraphic == null)
            return;

        if (judgmentValue > 0)
            button.targetGraphic.color = positiveRewardColor;
        else if (judgmentValue < 0)
            button.targetGraphic.color = negativeRewardColor;
        else
            button.targetGraphic.color = zeroRewardColor;
    }

    // 次の問題へ進むとき、選択肢ボタンの色を元に戻す
    private void ResetChoiceButtonColors()
    {
        Button left = GetChoiceButton(leftButton);
        Button right = GetChoiceButton(rightButton);

        if (left != null && left.targetGraphic != null)
            left.targetGraphic.color = leftButtonOriginalColor;

        if (right != null && right.targetGraphic != null)
            right.targetGraphic.color = rightButtonOriginalColor;
    }

    // =========================================================
    // タイマー
    // =========================================================

    private Coroutine questionTimerCoroutine;
    private const float questionTimeLimit = 20f;

    // =========================================================
    // 金額アニメーション
    // =========================================================

    private int displayedScore;
    private Coroutine moneyAnimationCoroutine;
    [SerializeField] private float moneyAnimationDuration = 1f;

    private int pendingBeforeMoney;
    private int pendingGained;
    private int pendingAfterMoney;
    private bool pendingTimeout;

    // =========================================================
    // エンディング分岐
    // endingPanelsは金額が低い順に登録する
    // endingUpperLimitsは各エンディングの上限金額（以上ではなく以下）
    // 例：-1, 49999, 99999 の場合
    // 0番目：-1円以下
    // 1番目：0～49,999円
    // 2番目：50,000～99,999円
    // 最後：100,000円以上
    // =========================================================

    [SerializeField] private GameObject[] endingPanels = new GameObject[4];
    [SerializeField] private int[] endingUpperLimits = new int[3];

    // =========================================================
    // 初期化・更新
    // =========================================================

    private void Start()
    {
        currentState = GameState.Title;
        displayedScore = score;
        CacheChoiceButtonColors();

        if (endingPanels != null)
        {
            foreach (GameObject panel in endingPanels)
            {
                if (panel != null)
                    panel.SetActive(false);
            }
        }

        if (answerResultPanel != null)
            answerResultPanel.SetActive(false);

        if (returnToTitleButton != null)
            returnToTitleButton.SetActive(false);

        if (dimOverlay != null)
            dimOverlay.SetActive(false);

        UpdateMoneyText();
        UpdateQuestionText();
    }

    private void Update()
    {
        // デバッグモードを切り替えられる画面
        bool canToggleDebugMode =
            currentState == GameState.Title ||
            currentState == GameState.Question ||
            currentState == GameState.FinalResult ||
            currentState == GameState.Detail;

        if (!canToggleDebugMode)
        {
            ResetDebugSequence();
        }
        else if (GUIUtility.keyboardControl == 0)
        {
            // Dキーによる従来の切り替え
            if (Input.GetKeyDown(KeyCode.D))
            {
                ResetDebugSequence();
                ToggleDebugMode();
            }
            else
            {
                // 隠しコマンドによる切り替え
                CheckDebugToggleSequence();
            }
        }
        else
        {
            // 入力欄を操作中は隠しコマンドを受け付けない
            ResetDebugSequence();
        }

        // 金額アニメーション中は、デバッグウィンドウ外のタップでスキップできる
        if (currentState == GameState.MoneyAnimating)
        {
            bool tappedOutsideDebugWindow = false;

            if (Input.GetMouseButtonDown(0))
            {
                tappedOutsideDebugWindow =
                    !IsPointerOverDebugWindow(Input.mousePosition);
            }

            if (Input.touchCount > 0 &&
                Input.GetTouch(0).phase == TouchPhase.Began)
            {
                tappedOutsideDebugWindow =
                    !IsPointerOverDebugWindow(Input.GetTouch(0).position);
            }

            if (tappedOutsideDebugWindow)
                FinishMoneyAnimation();

            return;
        }

        // それ以外の状態では、デバッグ画面の操作をゲーム側に渡さない
        if (debugMode)
            return;
    }

    // 画面座標をGUI座標へ変換し、クリック位置がデバッグウィンドウ内か判定する
    private bool IsPointerOverDebugWindow(Vector2 screenPosition)
    {
        if (!debugMode)
            return false;

        Vector2 guiPosition = new Vector2(
            screenPosition.x,
            Screen.height - screenPosition.y
        );

        return debugWindowRect.Contains(guiPosition);
    }

    // 隠しコマンドが3秒以内に正しい順番で入力されたか確認する
    private void CheckDebugToggleSequence()
    {
        if (debugSequenceIndex > 0 &&
            Time.unscaledTime - debugSequenceStartTime > debugSequenceTimeLimit)
        {
            ResetDebugSequence();
        }

        KeyCode pressedKey = KeyCode.None;

        for (int i = 0; i < debugToggleSequence.Length; i++)
        {
            if (Input.GetKeyDown(debugToggleSequence[i]))
            {
                pressedKey = debugToggleSequence[i];
                break;
            }
        }

        if (pressedKey == KeyCode.None)
            return;

        // 途中で順番を間違えた場合は最初からやり直す
        if (pressedKey != debugToggleSequence[debugSequenceIndex])
        {
            ResetDebugSequence();

            // 間違えたキーが先頭キーでもある場合は、新しい入力として扱う
            if (pressedKey == debugToggleSequence[0])
            {
                debugSequenceStartTime = Time.unscaledTime;
                debugSequenceIndex = 1;
            }

            return;
        }

        if (debugSequenceIndex == 0)
            debugSequenceStartTime = Time.unscaledTime;

        debugSequenceIndex++;

        if (debugSequenceIndex >= debugToggleSequence.Length)
        {
            ResetDebugSequence();
            ToggleDebugMode();
        }
    }

    private void ResetDebugSequence()
    {
        debugSequenceIndex = 0;
        debugSequenceStartTime = 0f;
    }

    private void UpdateMoneyText()
    {
        moneyText.text = "所持金：" + displayedScore.ToString("N0") + "円";
    }

    private void UpdateQuestionText()
    {
        // クエスチョンパネルを隠している間も、テキスト自体は有効にしておく
        if (questionTextObject != null)
            questionTextObject.SetActive(true);

        if (isPreQuestionPhase)
        {
            if (questionPanel != null) questionPanel.SetActive(false);
            leftButtonText.text = GetPreQuestionText(true, preQuestionIndex);
            rightButtonText.text = GetPreQuestionText(false, preQuestionIndex);
            return;
        }

        if (questionPanel != null) questionPanel.SetActive(true);
        if (questionTextDisplayMode == 0)
        {
            int remainingDays = 11 - round;
            questionText.text = "あと" + remainingDays + "日";
        }
        else questionText.text = round + "問目";

        int questionIndex = round - 1;
        leftButtonText.text = GetChoiceDisplayText(questionIndex, scoreCalculationMethodsA[questionIndex], probabilitiesA, outcomeMoneyA, customQuestionTextsA);
        rightButtonText.text = GetChoiceDisplayText(questionIndex, scoreCalculationMethodsB[questionIndex], probabilitiesB, outcomeMoneyB, customQuestionTextsB);
    }

    private string GetPreQuestionText(bool chooseA, int index)
    {
        string[] configuredTexts = chooseA ? preQuestionTextsA : preQuestionTextsB;
        string[] defaultTexts = chooseA ? defaultPreQuestionTextsA : defaultPreQuestionTextsB;

        if (index < 0)
            return "";

        // Inspectorに入力があればInspectorの値を優先する
        if (configuredTexts != null &&
            index < configuredTexts.Length &&
            !string.IsNullOrWhiteSpace(configuredTexts[index]))
        {
            return configuredTexts[index];
        }

        // Inspectorが空欄、または配列に該当要素がない場合はコード内の初期値を使う
        if (index < defaultTexts.Length)
            return defaultTexts[index];

        return "追加問題" + (index + 1) + (chooseA ? " A" : " B");
    }

    private void UpdateBackgroundForCurrentScore()
    {
        if (backgroundImage == null) return;
        Sprite target = score >= 0 ? nonNegativeMoneyBackground : negativeMoneyBackground;
        if (target != null) backgroundImage.sprite = target;
    }

    private void StartCurrentQuestion()
    {
        UpdateBackgroundForCurrentScore();
        UpdateQuestionText();
        StartQuestionTimer();
    }

    // =========================================================
    // 選択肢の説明文を自動生成
    // =========================================================

    private string GetChoiceDisplayText(
        int questionIndex,
        ScoreCalculationMethod method,
        int[,] probabilities,
        int[,] rewards,
        string[] customTexts)
    {
        // 手動入力がある場合は、自動生成より優先する
        if (customTexts != null &&
            questionIndex >= 0 &&
            questionIndex < customTexts.Length &&
            !string.IsNullOrWhiteSpace(customTexts[questionIndex]))
        {
            return customTexts[questionIndex];
        }

        string displayText = "";

        for (int i = 0; i < 3; i++)
        {
            int probability = probabilities[questionIndex, i];
            int reward = rewards[questionIndex, i];

            // 確率0％、または報酬0の結果は表示しない
            if (probability <= 0 || reward == 0)
                continue;

            string effect;

            switch (method)
            {
                case ScoreCalculationMethod.AddReward:
                    effect = FormatSignedCompactAmount(reward);
                    break;

                case ScoreCalculationMethod.AddRewardEveryAnswer:
                    effect = "毎ターン" + FormatSignedCompactAmount(reward);
                    break;

                case ScoreCalculationMethod.AddCurrentScore:
                    // 実際の計算式 currentScore + currentScore * reward / 100
                    // に対応する倍率を分数で表示する。
                    effect = "所持金を" + FormatScoreMultiplier(reward);
                    break;

                default:
                    effect = FormatSignedCompactAmount(reward);
                    break;
            }

            if (displayText.Length > 0)
                displayText += "\n";

            displayText += probability + "％で" + effect;
        }

        return displayText.Length > 0 ? displayText : "変化なし";
    }

    // 例：50000 → +5万、-20000 → -2万
    private string FormatSignedCompactAmount(int amount)
    {
        string sign = amount > 0 ? "+" : "";
        long value = amount;

        if (value % 10000L == 0)
            return sign + (value / 10000L).ToString("N0") + "万";

        return sign + value.ToString("N0");
    }

    // 現在の所持金に対する倍率を分数で表示する。
    // reward=-50なら1/2倍、reward=100なら2倍。
    private string FormatScoreMultiplier(int reward)
    {
        long numerator = 100L + reward;
        long denominator = 100L;

        long absNumerator = numerator < 0L ? -numerator : numerator;
        long divisor = GreatestCommonDivisor(absNumerator, denominator);

        numerator /= divisor;
        denominator /= divisor;

        if (denominator == 1L)
            return numerator + "倍";

        return numerator + "/" + denominator + "倍";
    }

    private long GreatestCommonDivisor(long a, long b)
    {
        while (b != 0L)
        {
            long remainder = a % b;
            a = b;
            b = remainder;
        }

        return a == 0L ? 1L : a;
    }

    // =========================================================
    // デバッグモード
    // =========================================================

    private void ToggleDebugMode()
    {
        if (!debugMode)
        {
            debugSelectedQuestion = Mathf.Clamp(round - 1, 0, 9);
            debugSelectedChoice = 0;
            LoadDebugInputs();
            debugMode = true;
        }
        else
        {
            // 適用ボタンを押していない入力内容は反映せず閉じる
            debugMode = false;
            GUI.FocusControl(null);
        }
    }

    private void OnGUI()
    {
        if (!debugMode)
            return;

        float windowWidth = Mathf.Min(540f, Screen.width - 20f);
        float windowHeight = Mathf.Min(650f, Screen.height - 20f);

        debugWindowRect.width = windowWidth;
        debugWindowRect.height = windowHeight;
        debugWindowRect.x = Mathf.Clamp(
            debugWindowRect.x, 0f, Mathf.Max(0f, Screen.width - windowWidth)
        );
        debugWindowRect.y = Mathf.Clamp(
            debugWindowRect.y, 0f, Mathf.Max(0f, Screen.height - windowHeight)
        );

        // デバッグ画面内の文字を少し大きくする
        int oldLabelFontSize = GUI.skin.label.fontSize;
        int oldButtonFontSize = GUI.skin.button.fontSize;
        int oldTextFieldFontSize = GUI.skin.textField.fontSize;
        int oldTextAreaFontSize = GUI.skin.textArea.fontSize;
        int oldWindowFontSize = GUI.skin.window.fontSize;

        GUI.skin.label.fontSize = 15;
        GUI.skin.button.fontSize = 15;
        GUI.skin.textField.fontSize = 15;
        GUI.skin.textArea.fontSize = 15;
        GUI.skin.window.fontSize = 15;

        debugWindowRect = GUI.Window(
            814271,
            debugWindowRect,
            DrawDebugWindow,
            "DEBUG MODE"
        );

        // デバッグ画面以外のGUIに影響しないよう元の文字サイズへ戻す
        GUI.skin.label.fontSize = oldLabelFontSize;
        GUI.skin.button.fontSize = oldButtonFontSize;
        GUI.skin.textField.fontSize = oldTextFieldFontSize;
        GUI.skin.textArea.fontSize = oldTextAreaFontSize;
        GUI.skin.window.fontSize = oldWindowFontSize;
    }

    private void DrawDebugWindow(int windowId)
    {
        debugScrollPosition = GUILayout.BeginScrollView(
            debugScrollPosition,
            GUILayout.Height(debugWindowRect.height - 55f)
        );

        GUILayout.Label("現在のゲーム：" + round + "問目");
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("最初に戻る", GUILayout.Height(36f)))
        {
            ReturnToTitle();
        }

        if (currentState == GameState.Question)
        {
            if (GUILayout.Button(
                debugTimerPaused ? "カウント再生" : "カウント一時停止",
                GUILayout.Height(36f)))
            {
                debugTimerPaused = !debugTimerPaused;
            }
        }
        else
        {
            GUILayout.Label("カウント操作は問題表示中のみ可能です。");
        }

        if (GUILayout.Button("閉じる（D）", GUILayout.Height(36f)))
        {
            debugMode = false;
            GUI.FocusControl(null);
        }

        GUILayout.EndHorizontal();

        GUILayout.Space(8f);
        GUILayout.Label("クエスチョンテキストの表示");
        int nextQuestionTextDisplayMode = GUILayout.Toolbar(
            questionTextDisplayMode,
            new string[] { "あと〇日", "〇問目" }
        );

        if (nextQuestionTextDisplayMode != questionTextDisplayMode)
        {
            questionTextDisplayMode = nextQuestionTextDisplayMode;
            UpdateQuestionText();
        }

        GUILayout.Space(8f);
        GUILayout.Label("編集する問題");
        string[] questionLabels =
        {
            "1問目", "2問目", "3問目", "4問目", "5問目",
            "6問目", "7問目", "8問目", "9問目", "10問目"
        };
        int nextQuestion = GUILayout.SelectionGrid(
            debugSelectedQuestion,
            questionLabels,
            5
        );

        if (nextQuestion != debugSelectedQuestion)
        {
            if (TryApplyDebugInputs())
            {
                debugSelectedQuestion = nextQuestion;
                LoadDebugInputs();
            }
        }

        GUILayout.Space(6f);
        GUILayout.Label("編集する選択肢");
        int nextChoice = GUILayout.Toolbar(
            debugSelectedChoice,
            new string[] { "A", "B" }
        );

        if (nextChoice != debugSelectedChoice)
        {
            if (TryApplyDebugInputs())
            {
                debugSelectedChoice = nextChoice;
                LoadDebugInputs();
            }
        }

        GUILayout.Space(6f);
        GUILayout.Label("計算方法");
        string[] methodLabels =
        {
            "報酬を加算",
            "毎ターン加算",
            "所持金倍率"
        };
        debugCalculationMethodIndex = GUILayout.Toolbar(
            debugCalculationMethodIndex,
            methodLabels
        );

        GUILayout.Space(6f);
        GUILayout.Label("各結果の確率と報酬");
        GUILayout.BeginHorizontal();
        GUILayout.Label("結果", GUILayout.Width(48f));
        GUILayout.Label("確率（％）", GUILayout.Width(90f));
        GUILayout.Label("報酬", GUILayout.Width(110f));
        GUILayout.EndHorizontal();

        for (int i = 0; i < 3; i++)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("結果" + (i + 1), GUILayout.Width(48f));
            debugProbabilityInputs[i] = GUILayout.TextField(
                debugProbabilityInputs[i],
                GUILayout.Width(90f)
            );
            debugRewardInputs[i] = GUILayout.TextField(
                debugRewardInputs[i],
                GUILayout.Width(110f)
            );
            GUILayout.EndHorizontal();
        }

        GUILayout.Space(8f);
        decimal expectedValue;
        string expectedValueError;

        if (TryCalculateDebugExpectedValue(
            out expectedValue,
            out expectedValueError))
        {
            string expectedSign = expectedValue > 0m ? "+" : "";
            GUILayout.Label(
                "今回の増加額の期待値：" +
                expectedSign + expectedValue.ToString("N2") + "円"
            );
        }
        else
        {
            GUILayout.Label("期待値を計算できません：" + expectedValueError);
        }

        GUILayout.Space(6f);
        GUILayout.Label("個別の問題文（空欄なら自動生成）");
        debugCustomTextInput = GUILayout.TextArea(
            debugCustomTextInput,
            GUILayout.MinHeight(65f)
        );

        GUILayout.Label("確率3つの合計は100％にしてください。");
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("設定を反映", GUILayout.Height(36f)))
            TryApplyDebugInputs();

        if (GUILayout.Button("読み込み直す", GUILayout.Height(36f)))
            LoadDebugInputs();

        GUILayout.EndHorizontal();

        if (GUILayout.Button("GameManager.cs用コードをコピー・保存", GUILayout.Height(40f)))
            SaveDebugSettingsCode();

        if (!string.IsNullOrEmpty(debugSavedFilePath))
        {
            GUILayout.Space(6f);
            GUILayout.Label("保存したファイルの場所");
            GUILayout.TextField(debugSavedFilePath);

            GUILayout.BeginHorizontal();

            if (GUILayout.Button("保存先をコピー", GUILayout.Height(32f)))
            {
                GUIUtility.systemCopyBuffer = debugSavedFilePath;
                debugValidationMessage = "保存先をクリップボードにコピーしました。";
            }

#if UNITY_EDITOR
            if (GUILayout.Button("保存したファイルを表示", GUILayout.Height(32f)))
            {
                if (File.Exists(debugSavedFilePath))
                    EditorUtility.RevealInFinder(debugSavedFilePath);
                else
                    debugValidationMessage = "保存ファイルが見つかりません。";
            }
#endif

            GUILayout.EndHorizontal();
        }

        if (!string.IsNullOrEmpty(debugValidationMessage))
            GUILayout.Label(debugValidationMessage);

        GUILayout.EndScrollView();
        GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
    }

    // デバッグ画面で編集した全設定をGameManager.csに貼り付けられるコードとして保存する
    private void SaveDebugSettingsCode()
    {
        // 現在編集中の内容も含めるため、先に入力を検証して反映する
        if (!TryApplyDebugInputs())
            return;

        string code = BuildDebugSettingsCode();

        // すぐに貼り付けられるよう、クリップボードにもコピーする
        GUIUtility.systemCopyBuffer = code;

        // Unityエディターで実行している場合はAssets直下へ保存する。
        // ビルド版ではアプリ専用の保存領域へ保存する。
#if UNITY_EDITOR
        string saveDirectory = Application.dataPath;
#else
        string saveDirectory = Application.persistentDataPath;
#endif

        string savePath = Path.Combine(
            saveDirectory,
            "GameManagerSettings.txt"
        );

        try
        {
            Directory.CreateDirectory(saveDirectory);
            File.WriteAllText(savePath, code, Encoding.UTF8);
            debugSavedFilePath = savePath;

#if UNITY_EDITOR
            AssetDatabase.Refresh();
#endif

#if UNITY_EDITOR
            debugValidationMessage =
                "コードをコピーし、Assets/GameManagerSettings.txt に保存しました。";
#else
            debugValidationMessage =
                "コードをコピーし、アプリの保存領域に保存しました。下の「保存先をコピー」で場所をコピーできます。";
#endif
        }
        catch (System.Exception exception)
        {
            debugValidationMessage =
                "コードはコピーしましたが、ファイル保存に失敗しました。";
            Debug.LogWarning(
                "GameManagerSettings.txtを保存できませんでした。 " +
                exception.Message
            );
        }
    }

    // GameManager.cs内の設定フィールドを置き換えられる形式で生成する
    private string BuildDebugSettingsCode()
    {
        StringBuilder code = new StringBuilder();

        code.AppendLine("// デバッグモードから書き出した設定です。");
        code.AppendLine("// GameManager.cs内の同名フィールド定義と置き換えてください。");
        code.AppendLine();

        AppendCalculationMethodArray(
            code, "scoreCalculationMethodsA", scoreCalculationMethodsA
        );
        AppendCalculationMethodArray(
            code, "scoreCalculationMethodsB", scoreCalculationMethodsB
        );

        AppendIntMatrix(code, "probabilitiesA", probabilitiesA);
        AppendIntMatrix(code, "outcomeMoneyA", outcomeMoneyA);
        AppendIntMatrix(code, "probabilitiesB", probabilitiesB);
        AppendIntMatrix(code, "outcomeMoneyB", outcomeMoneyB);

        AppendStringArray(code, "customQuestionTextsA", customQuestionTextsA);
        AppendStringArray(code, "customQuestionTextsB", customQuestionTextsB);

        return code.ToString();
    }

    private void AppendCalculationMethodArray(
        StringBuilder code,
        string fieldName,
        ScoreCalculationMethod[] values)
    {
        code.AppendLine("private ScoreCalculationMethod[] " + fieldName + " =");
        code.AppendLine("{");

        for (int i = 0; i < values.Length; i++)
        {
            string suffix = i == values.Length - 1 ? "" : ",";
            code.AppendLine("    ScoreCalculationMethod." + values[i] + suffix);
        }

        code.AppendLine("};");
        code.AppendLine();
    }

    private void AppendIntMatrix(
        StringBuilder code,
        string fieldName,
        int[,] values)
    {
        code.AppendLine("private int[,] " + fieldName + " =");
        code.AppendLine("{");

        for (int row = 0; row < values.GetLength(0); row++)
        {
            code.Append("    { ");

            for (int column = 0; column < values.GetLength(1); column++)
            {
                if (column > 0)
                    code.Append(", ");

                code.Append(values[row, column]);
            }

            string suffix = row == values.GetLength(0) - 1 ? " }" : " },";
            code.AppendLine(suffix);
        }

        code.AppendLine("};");
        code.AppendLine();
    }

    private void AppendStringArray(
        StringBuilder code,
        string fieldName,
        string[] values)
    {
        code.AppendLine("[SerializeField] private string[] " + fieldName + " =");
        code.AppendLine("{");

        for (int i = 0; i < values.Length; i++)
        {
            string suffix = i == values.Length - 1 ? "" : ",";
            code.AppendLine(
                "    \"" + EscapeCSharpString(values[i]) + "\"" + suffix
            );
        }

        code.AppendLine("};");
        code.AppendLine();
    }

    // 問題文に含まれる改行・引用符などをC#文字列として安全に書き出す
    private string EscapeCSharpString(string value)
    {
        return (value ?? "")
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\r", "\\r")
            .Replace("\n", "\\n")
            .Replace("\t", "\\t");
    }

    // デバッグ画面で編集中の値から、今回の増加額の期待値を計算する
    // 既存の継続報酬は含めず、AddRewardEveryAnswerも今回追加する分だけを使う
    private bool TryCalculateDebugExpectedValue(
        out decimal expectedValue,
        out string errorMessage)
    {
        expectedValue = 0m;
        errorMessage = "";

        int[] probabilities = new int[3];
        int[] rewards = new int[3];
        int probabilityTotal = 0;

        for (int i = 0; i < 3; i++)
        {
            if (!int.TryParse(debugProbabilityInputs[i], out probabilities[i]))
            {
                errorMessage = "確率は整数で入力してください。";
                return false;
            }

            if (probabilities[i] < 0 || probabilities[i] > 100)
            {
                errorMessage = "確率は0～100の範囲で入力してください。";
                return false;
            }

            if (!int.TryParse(debugRewardInputs[i], out rewards[i]))
            {
                errorMessage = "報酬は整数で入力してください。";
                return false;
            }

            probabilityTotal += probabilities[i];
        }

        if (probabilityTotal != 100)
        {
            errorMessage =
                "確率の合計が" + probabilityTotal +
                "％です（100％にしてください）。";
            return false;
        }

        for (int i = 0; i < 3; i++)
        {
            decimal outcomeIncrease = rewards[i];

            if (debugCalculationMethodIndex ==
                (int)ScoreCalculationMethod.AddCurrentScore)
            {
                // ゲーム内と同じく、各結果の増加額を整数にしてから期待値へ加える
                outcomeIncrease = decimal.Truncate(
                    (decimal)score * rewards[i] / 100m
                );
            }

            // AddRewardEveryAnswerは今回新しく加える報酬だけを対象にする
            expectedValue +=
                outcomeIncrease * probabilities[i] / 100m;
        }

        return true;
    }

    private void LoadDebugInputs()
    {
        int questionIndex = Mathf.Clamp(debugSelectedQuestion, 0, 9);
        int[,] probabilities = debugSelectedChoice == 0
            ? probabilitiesA
            : probabilitiesB;
        int[,] rewards = debugSelectedChoice == 0
            ? outcomeMoneyA
            : outcomeMoneyB;
        ScoreCalculationMethod[] methods = debugSelectedChoice == 0
            ? scoreCalculationMethodsA
            : scoreCalculationMethodsB;
        string[] customTexts = debugSelectedChoice == 0
            ? customQuestionTextsA
            : customQuestionTextsB;

        for (int i = 0; i < 3; i++)
        {
            debugProbabilityInputs[i] =
                probabilities[questionIndex, i].ToString();
            debugRewardInputs[i] =
                rewards[questionIndex, i].ToString();
        }

        debugCalculationMethodIndex = (int)methods[questionIndex];
        debugCustomTextInput = customTexts[questionIndex] ?? "";
        debugValidationMessage = "";
    }

    private bool TryApplyDebugInputs()
    {
        int[] newProbabilities = new int[3];
        int[] newRewards = new int[3];
        int probabilityTotal = 0;

        for (int i = 0; i < 3; i++)
        {
            if (!int.TryParse(debugProbabilityInputs[i], out newProbabilities[i]))
            {
                debugValidationMessage =
                    "結果" + (i + 1) + "の確率を整数で入力してください。";
                return false;
            }

            if (newProbabilities[i] < 0 || newProbabilities[i] > 100)
            {
                debugValidationMessage =
                    "確率は0～100の範囲で入力してください。";
                return false;
            }

            if (!int.TryParse(debugRewardInputs[i], out newRewards[i]))
            {
                debugValidationMessage =
                    "結果" + (i + 1) + "の報酬を整数で入力してください。";
                return false;
            }

            probabilityTotal += newProbabilities[i];
        }

        if (probabilityTotal != 100)
        {
            debugValidationMessage =
                "確率の合計が" + probabilityTotal +
                "％です。合計を100％にしてください。";
            return false;
        }

        int questionIndex = Mathf.Clamp(debugSelectedQuestion, 0, 9);
        int[,] probabilities = debugSelectedChoice == 0
            ? probabilitiesA
            : probabilitiesB;
        int[,] rewards = debugSelectedChoice == 0
            ? outcomeMoneyA
            : outcomeMoneyB;
        ScoreCalculationMethod[] methods = debugSelectedChoice == 0
            ? scoreCalculationMethodsA
            : scoreCalculationMethodsB;
        string[] customTexts = debugSelectedChoice == 0
            ? customQuestionTextsA
            : customQuestionTextsB;

        for (int i = 0; i < 3; i++)
        {
            probabilities[questionIndex, i] = newProbabilities[i];
            rewards[questionIndex, i] = newRewards[i];
        }

        methods[questionIndex] =
            (ScoreCalculationMethod)Mathf.Clamp(
                debugCalculationMethodIndex, 0, 2
            );

        customTexts[questionIndex] =
            string.IsNullOrWhiteSpace(debugCustomTextInput)
                ? ""
                : debugCustomTextInput;

        if (currentState == GameState.Question &&
            questionIndex == round - 1)
        {
            UpdateQuestionText();
        }

        debugValidationMessage = "設定を反映しました。";
        return true;
    }

    // =========================================================
    // タイマー処理
    // =========================================================

    private void StartQuestionTimer()
    {
        if (questionTimerCoroutine != null)
            StopCoroutine(questionTimerCoroutine);

        questionTimeRemaining = questionTimeLimit;
        debugTimerPaused = false;
        questionTimerCoroutine = StartCoroutine(QuestionTimer());
    }

    private void StopQuestionTimer()
    {
        if (questionTimerCoroutine != null)
        {
            StopCoroutine(questionTimerCoroutine);
            questionTimerCoroutine = null;
        }

        debugTimerPaused = false;
    }

    private IEnumerator QuestionTimer()
    {
        questionTimerText.gameObject.SetActive(true);

        while (questionTimeRemaining > 0f)
        {
            if (debugTimerPaused)
            {
                questionTimerText.text =
                    "一時停止：残り " +
                    Mathf.CeilToInt(questionTimeRemaining) + " 秒";

                yield return null;
                continue;
            }

            questionTimerText.text =
                "残り " + Mathf.CeilToInt(questionTimeRemaining) + " 秒";

            yield return null;
            questionTimeRemaining -= Time.deltaTime;
        }

        if (currentState != GameState.Question)
        {
            questionTimerCoroutine = null;
            yield break;
        }

        // 0秒の表示を画面に反映してから、未選択の回答結果へ進む
        questionTimeRemaining = 0f;
        questionTimerText.text = "残り 0 秒";
        yield return null;

        questionTimerCoroutine = null;

        if (currentState != GameState.Question)
            yield break;

        if (!isPreQuestionPhase)
        {
            moneyAtChoice[round - 1] = score;
            moneyAfterChoice[round - 1] = score;
            selectedChoices[round - 1] = "未選択";
            selectedValues[round - 1] = -1;
        }

        BeginMoneyAnimation(score, 0, score, true);
    }

    // =========================================================
    // A・Bの選択
    // =========================================================

    public void SelectA() { SelectChoice(true); }
    public void SelectB() { SelectChoice(false); }

    private void SelectChoice(bool chooseA)
    {
        if (currentState != GameState.Question) return;
        StopQuestionTimer();
        selected = chooseA ? "A" : "B";
        int index = isPreQuestionPhase ? preQuestionIndex : round - 1;

        int[,] chances = isPreQuestionPhase
            ? (chooseA ? preQuestionProbabilitiesA : preQuestionProbabilitiesB)
            : (chooseA ? probabilitiesA : probabilitiesB);
        int[,] rewards = isPreQuestionPhase
            ? (chooseA ? preQuestionRewardsA : preQuestionRewardsB)
            : (chooseA ? outcomeMoneyA : outcomeMoneyB);

        ScoreCalculationMethod method;
        if (isPreQuestionPhase)
        {
            int raw = (chooseA ? preQuestionMethodsA : preQuestionMethodsB)[index];
            method = (ScoreCalculationMethod)Mathf.Clamp(raw, 0, 2);
        }
        else
        {
            method = chooseA ? scoreCalculationMethodsA[index] : scoreCalculationMethodsB[index];
            moneyAtChoice[index] = score;
            selectedChoices[index] = chooseA ? "A" : "B";
            selectedValues[index] = chooseA ? valuesA[index] : valuesB[index];
        }

        int beforeMoney = score;
        int outcome = RollThreeProbabilities(chances[index, 0], chances[index, 1], chances[index, 2]);
        if (outcome == 0) { StartQuestionTimer(); return; }

        int reward = rewards[index, outcome - 1];
        int afterScore = CalculateScore(score, reward, method);
        int judgmentValue = method == ScoreCalculationMethod.AddRewardEveryAnswer
            ? recurringBonusPerAnswer
            : method == ScoreCalculationMethod.AddCurrentScore
                ? beforeMoney * reward / 100
                : reward;

        SetSelectedChoiceColor(chooseA, judgmentValue);
        int gained = afterScore - score;
        score = afterScore;
        if (!isPreQuestionPhase) moneyAfterChoice[index] = score;

        BeginMoneyAnimation(beforeMoney, gained, score);
        Debug.Log(score);
    }

    // =========================================================
    // 金額アニメーション
    // =========================================================

    private void BeginMoneyAnimation(
        int beforeMoney,
        int gained,
        int afterMoney,
        bool timeout = false)
    {
        pendingBeforeMoney = beforeMoney;
        pendingGained = gained;
        pendingAfterMoney = afterMoney;
        pendingTimeout = timeout;

        currentState = GameState.MoneyAnimating;
        isShowingAnswerResult = true;

        // 金額アニメーション開始時点でA/Bボタンを操作不可にする
        SetChoiceButtonsInteractable(false);

        displayedScore = beforeMoney;
        UpdateMoneyText();

        if (timeout ||
            beforeMoney == afterMoney ||
            moneyAnimationDuration <= 0f)
        {
            FinishMoneyAnimation();
            return;
        }

        if (moneyAnimationCoroutine != null)
            StopCoroutine(moneyAnimationCoroutine);

        moneyAnimationCoroutine = StartCoroutine(AnimateMoney());
    }

    private IEnumerator AnimateMoney()
    {
        float elapsed = 0f;

        while (elapsed < moneyAnimationDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / moneyAnimationDuration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            displayedScore = Mathf.RoundToInt(
                Mathf.Lerp(pendingBeforeMoney, pendingAfterMoney, eased)
            );

            UpdateMoneyText();
            yield return null;
        }

        moneyAnimationCoroutine = null;
        FinishMoneyAnimation();
    }

    private void FinishMoneyAnimation()
    {
        if (currentState != GameState.MoneyAnimating)
            return;

        if (moneyAnimationCoroutine != null)
        {
            StopCoroutine(moneyAnimationCoroutine);
            moneyAnimationCoroutine = null;
        }

        displayedScore = pendingAfterMoney;
        UpdateMoneyText();

        // 金額アニメーション終了後は、必ず回答結果画面へ進む。
        // エンディング判定は10問目の回答結果画面をタップした後に行う。
        StartCoroutine(
            ShowAnswerResult(
                pendingBeforeMoney,
                pendingGained,
                pendingAfterMoney,
                pendingTimeout
            )
        );
    }

    // =========================================================
    // クリック・タップ入力待ち
    // 押してから離したときに終了する
    // =========================================================

    private IEnumerator WaitForClickRelease()
    {
        // 直前の入力が離されるまで待つ
        while (Input.GetMouseButton(0) || Input.touchCount > 0)
            yield return null;

        bool mousePressed = false;
        bool touchPressed = false;

        while (true)
        {
            // デバッグウィンドウ内で始まったクリックは回答結果画面の操作に使わない
            if (Input.GetMouseButtonDown(0) &&
                !IsPointerOverDebugWindow(Input.mousePosition))
            {
                mousePressed = true;
            }

            if (mousePressed && Input.GetMouseButtonUp(0))
                yield break;

            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);

                if (touch.phase == TouchPhase.Began &&
                    !IsPointerOverDebugWindow(touch.position))
                {
                    touchPressed = true;
                }

                if (touchPressed &&
                    (touch.phase == TouchPhase.Ended ||
                     touch.phase == TouchPhase.Canceled))
                {
                    yield break;
                }
            }

            yield return null;
        }
    }

    // =========================================================
    // 選択結果画面
    // =========================================================

    private IEnumerator ShowAnswerResult(
        int beforeMoney,
        int gained,
        int afterMoney,
        bool timeout = false)
    {
        currentState = GameState.AnswerResult;
        isShowingAnswerResult = true;

        // 回答結果画面中はA/Bボタンを押せないようにする
        SetChoiceButtonsInteractable(false);


        string gainedText = (gained >= 0 ? "+" : "") + gained.ToString("N0");

        if (timeout)
        {
            answerResultText.text =
                "あなたは選択しなかった\n\n" +
                "画面をタップして次へ";
        }
        else
        {
            answerResultText.text =
                "回答前の金額：" + beforeMoney.ToString("N0") + "円\n" +
                "獲得金額：" + gainedText + "円\n" +
                "回答後の金額：" + afterMoney.ToString("N0") + "円\n\n" +
                "画面をタップして次へ";
        }

        // AnswerResultPanelが表示される瞬間に暗幕を表示する
        if (dimOverlay != null)
            dimOverlay.SetActive(true);

        answerResultPanel.SetActive(true);
        answerResultText.gameObject.SetActive(true);

        if (!isPreQuestionPhase && round == 10)
            SaveDetails();

        yield return WaitForClickRelease();

        // AnswerResultPanelがタップされたので暗幕を解除する
        if (dimOverlay != null)
            dimOverlay.SetActive(false);

        answerResultPanel.SetActive(false);

        if (isPreQuestionPhase)
        {
            preQuestionIndex++;
            if (preQuestionIndex >= PreQuestionCount)
            {
                isPreQuestionPhase = false;
                preQuestionIndex = 0;
                round = 1;
            }
            ResetChoiceButtonColors();
            leftButton.SetActive(true);
            rightButton.SetActive(true);
            SetChoiceButtonsInteractable(true);
            currentState = GameState.Question;
            isShowingAnswerResult = false;
            StartCurrentQuestion();
        }
        else if (round < 10)
        {
            round++;
            ResetChoiceButtonColors();
            leftButton.SetActive(true);
            rightButton.SetActive(true);
            SetChoiceButtonsInteractable(true);
            currentState = GameState.Question;
            isShowingAnswerResult = false;
            StartCurrentQuestion();
        }
        else
        {
            isShowingAnswerResult = false;

            // 10問目の回答結果画面をタップした後、最終金額でエンディングを選ぶ
            GameObject selectedEndingPanel = GetEndingPanel(score);

            if (selectedEndingPanel != null)
            {
                currentState = GameState.Ending;
                selectedEndingPanel.SetActive(true);

                yield return WaitForClickRelease();

                selectedEndingPanel.SetActive(false);
            }

            currentState = GameState.FinalResult;
            HideGameUI();
            StartCoroutine(ShowResult());
        }
    }

    // =========================================================
    // 最終金額に対応するエンディングを取得
    // =========================================================

    private GameObject GetEndingPanel(int finalScore)
    {
        if (endingPanels == null || endingPanels.Length == 0)
        {
            Debug.LogWarning("EndingPanelsがInspectorに設定されていません。");
            return null;
        }

        if (endingUpperLimits == null ||
            endingUpperLimits.Length != endingPanels.Length - 1)
        {
            Debug.LogError(
                "EndingUpperLimitsの要素数は、EndingPanelsの要素数より1少なくしてください。"
            );
            return null;
        }

        // 上限金額を低い順に調べ、最初に当てはまるエンディングを使う
        for (int i = 0; i < endingUpperLimits.Length; i++)
        {
            if (finalScore <= endingUpperLimits[i])
            {
                if (endingPanels[i] == null)
                    Debug.LogError("EndingPanelsのElement " + i + " が未設定です。");

                return endingPanels[i];
            }
        }

        // すべての上限を超えた場合は最後のエンディング
        int lastIndex = endingPanels.Length - 1;

        if (endingPanels[lastIndex] == null)
            Debug.LogError("EndingPanelsのElement " + lastIndex + " が未設定です。");

        return endingPanels[lastIndex];
    }

    // =========================================================
    // 選択傾向
    // =========================================================

    private void CheckTendency()
    {
        int safeCount = 0;
        int riskCount = 0;

        for (int i = 0; i < selectedValues.Length; i++)
        {
            if (selectedValues[i] == 0)
                safeCount++;
            else if (selectedValues[i] == 1)
                riskCount++;
        }

        int tendencyIndex;
        string tendencyName;
        string description;

        if (safeCount == 10)
        {
            tendencyIndex = 0;
            tendencyName = "チキン";
            description = "チキン";
        }
        else if (safeCount > 5)
        {
            tendencyIndex = 1;
            tendencyName = "安全志向";
            description = "ややチキン";
        }
        else if (riskCount == 9)
        {
            tendencyIndex = 2;
            tendencyName = "ギャンブラー";
            description = "ギャンブラー";
        }
        else if (riskCount > 5)
        {
            tendencyIndex = 3;
            tendencyName = "リスク志向";
            description = "ややギャンブラー";
        }
        else
        {
            tendencyIndex = 4;
            tendencyName = "バランス型";
            description = "普通";
        }

        resultTendencyText.text = "選択傾向：" + tendencyName;

        if (tendencyImages != null &&
            tendencyImages.Length > tendencyIndex &&
            tendencyImages[tendencyIndex] != null)
        {
            tendencyImage.sprite = tendencyImages[tendencyIndex];
            tendencyImage.enabled = true;
        }
        else
        {
            tendencyImage.enabled = false;
            Debug.LogWarning(tendencyName + "の画像が設定されていません。");
        }

        tendencyDescriptionText.text = description;
    }

    // =========================================================
    // 最終結果
    // =========================================================

    private IEnumerator ShowResult()
    {
        currentState = GameState.FinalResult;

        yield return new WaitForSeconds(1f);

        resultMoneyText.text =
            "最終所持金：" + score.ToString("N0") + "p";
        resultMoneyText.gameObject.SetActive(true);

        yield return new WaitForSeconds(1f);

        CheckTendency();
        resultTendencyText.gameObject.SetActive(true);

        detailButton.SetActive(true);

        if (returnToTitleButton != null)
            returnToTitleButton.SetActive(true);
    }

    // =========================================================
    // 詳細画面
    // =========================================================

    public void ShowDetails()
    {
        currentState = GameState.Detail;

        resultMoneyText.gameObject.SetActive(false);
        resultTendencyText.gameObject.SetActive(false);

        string detail = "";

        for (int i = 0; i < 10; i++)
        {
            string tendency;

            if (selectedValues[i] == 0)
                tendency = "安全";
            else if (selectedValues[i] == 1)
                tendency = "リスク";
            else
                tendency = "未選択";

            string beforeMoney =
                moneyAtChoice[i].ToString("N0").PadLeft(11) + "p";

            string afterMoney =
                moneyAfterChoice[i].ToString("N0").PadLeft(11) + "p";

            string choice;

            if (selectedChoices[i] == "A")
                choice = "A     ";
            else if (selectedChoices[i] == "B")
                choice = "B     ";
            else
                choice = "未選択";

            detail +=
                (i + 1).ToString().PadLeft(2) + "問目　" +
                beforeMoney + " → " +
                afterMoney + "　" +
                choice + "　" +
                tendency + "\n";
        }

        resultDetailText.text = detail;
        resultDetailText.gameObject.SetActive(true);
        detailButtonText.text = "戻る";
    }

    public void HideDetail()
    {
        currentState = GameState.FinalResult;

        resultDetailText.gameObject.SetActive(false);
        resultMoneyText.gameObject.SetActive(true);
        resultTendencyText.gameObject.SetActive(true);

        detailButtonText.text = "詳細";
    }

    public void DetailButton()
    {
        if (resultDetailText.gameObject.activeSelf)
            HideDetail();
        else
            ShowDetails();
    }

    // =========================================================
    // タイトル画面へ戻る
    // =========================================================

    public void ReturnToTitle()
    {
        // 進行中のタイマー・アニメーション・画面遷移をすべて停止する
        StopAllCoroutines();
        questionTimerCoroutine = null;
        moneyAnimationCoroutine = null;

        // ゲーム進行状態を初期化する
        currentState = GameState.Title;
        score = -1000000;
        displayedScore = score;
        round = 1;
        isPreQuestionPhase = true;
        preQuestionIndex = 0;
        selected = null;
        isShowingAnswerResult = false;
        recurringBonusPerAnswer = 0;
        questionTimeRemaining = questionTimeLimit;

        // アニメーション途中の値も初期化する
        pendingBeforeMoney = score;
        pendingGained = 0;
        pendingAfterMoney = score;
        pendingTimeout = false;

        // 今回のプレイで記録した選択結果を消去する
        for (int i = 0; i < 10; i++)
        {
            selectedValues[i] = -1;
            selectedChoices[i] = null;
            moneyAtChoice[i] = 0;
            moneyAfterChoice[i] = 0;
        }

        // デバッグ画面の一時状態だけを初期化する
        // 問題データ本体（確率・報酬・計算方法・個別問題文）は変更しない
        // タイトルへ戻ってもデバッグモードは開いたままにする
        debugTimerPaused = false;
        ResetDebugSequence();
        debugSelectedQuestion = 0;
        debugSelectedChoice = 0;
        debugCalculationMethodIndex = 0;
        debugScrollPosition = Vector2.zero;
        debugValidationMessage = "";
        debugSavedFilePath = "";
        debugWindowRect = new Rect(20f, 20f, 540f, 650f);
        GUI.FocusControl(null);
        LoadDebugInputs();

        // A/Bボタンの色と押下状態を初期状態へ戻す
        SetChoiceButtonsInteractable(true);
        ResetChoiceButtonColors();

        // タイマー表示を初期状態へ戻して非表示にする
        if (questionTimerText != null)
        {
            questionTimerText.text =
                "残り " + Mathf.CeilToInt(questionTimeLimit) + " 秒";
            questionTimerText.gameObject.SetActive(false);
        }

        // 回答結果の表示を消す
        if (answerResultText != null)
            answerResultText.text = "";

        if (answerResultPanel != null)
            answerResultPanel.SetActive(false);

        if (dimOverlay != null)
            dimOverlay.SetActive(false);

        // 最終結果・詳細画面の表示内容を消す
        if (resultDetailText != null)
        {
            resultDetailText.text = "";
            resultDetailText.gameObject.SetActive(false);
        }

        if (resultMoneyText != null)
        {
            resultMoneyText.text = "";
            resultMoneyText.gameObject.SetActive(false);
        }

        if (resultTendencyText != null)
        {
            resultTendencyText.text = "";
            resultTendencyText.gameObject.SetActive(false);
        }

        if (tendencyDescriptionText != null)
            tendencyDescriptionText.text = "";

        if (tendencyImage != null)
            tendencyImage.enabled = false;

        if (gameEndText != null)
            gameEndText.text = "";

        if (detailButton != null)
            detailButton.SetActive(false);

        if (returnToTitleButton != null)
            returnToTitleButton.SetActive(false);

        if (detailButtonText != null)
            detailButtonText.text = "詳細";

        // エンディング画面をすべて閉じる
        if (endingPanels != null)
        {
            foreach (GameObject panel in endingPanels)
            {
                if (panel != null)
                    panel.SetActive(false);
            }
        }

        // ゲーム画面の子UIを次回開始時に使える状態へ戻す
        if (moneyPanel != null)
            moneyPanel.SetActive(true);

        if (questionPanel != null)
            questionPanel.SetActive(true);

        if (leftButton != null)
            leftButton.SetActive(true);

        if (rightButton != null)
            rightButton.SetActive(true);

        // 結果画面とゲーム画面を閉じ、タイトル画面を表示する
        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (gameplayPanel != null)
            gameplayPanel.SetActive(false);

        if (titlePanel != null)
            titlePanel.SetActive(true);

        UpdateMoneyText();
        UpdateQuestionText();
    }

    // =========================================================
    // ゲーム開始・画面切り替え
    // =========================================================

    public void StartGame()
    {
        currentState = GameState.Question;
        isShowingAnswerResult = false;

        displayedScore = score;
        UpdateMoneyText();

        titlePanel.SetActive(false);
        gameplayPanel.SetActive(true);

        if (dimOverlay != null)
            dimOverlay.SetActive(false);

        moneyPanel.SetActive(true);
        leftButton.SetActive(true);
        rightButton.SetActive(true);
        SetChoiceButtonsInteractable(true);

        isPreQuestionPhase = showPreQuestions;
        preQuestionIndex = 0;
        round = 1;
        StartCurrentQuestion();
    }

    private void HideGameUI()
    {
        gameplayPanel.SetActive(false);
        resultPanel.SetActive(true);
    }

    // =========================================================
    // 結果保存
    // =========================================================

    public void SaveDetails()
    {
        string detail = "";

        for (int i = 0; i < 10; i++)
        {
            string tendency;

            if (selectedValues[i] == 0)
                tendency = "安全";
            else if (selectedValues[i] == 1)
                tendency = "リスク";
            else
                tendency = "未選択";

            detail +=
                (i + 1).ToString().PadLeft(2) + "問目  " +
                moneyAtChoice[i].ToString("N0").PadLeft(12) + "円  →  " +
                moneyAfterChoice[i].ToString("N0").PadLeft(12) + "円  " +
                selectedChoices[i] + "  " +
                tendency + "\n";
        }

        string path = Path.Combine(
            Application.persistentDataPath,
            "GameResult.txt"
        );

        File.AppendAllText(
            path,
            "\n\n===== ゲーム結果 " +
            System.DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss") +
            " =====\n" +
            detail
        );

        Debug.Log(path);
    }

    // =========================================================
    // 3種類の確率抽選
    // =========================================================

    private int RollThreeProbabilities(int p1, int p2, int p3)
    {
        if (p1 < 0 || p2 < 0 || p3 < 0 ||
            p1 + p2 + p3 != 100)
        {
            Debug.LogError("3つの確率の合計を100%にしてください。");
            return 0;
        }

        int random = Random.Range(1, 101);

        if (random <= p1)
            return 1;
        else if (random <= p1 + p2)
            return 2;
        else
            return 3;
    }

    // =========================================================
    // 所持金の計算
    // =========================================================

    private int CalculateScore(
        int currentScore,
        int reward,
        ScoreCalculationMethod method)
    {
        // この問題の回答時に継続報酬へ登録
        if (method == ScoreCalculationMethod.AddRewardEveryAnswer)
            recurringBonusPerAnswer += reward;

        switch (method)
        {
            case ScoreCalculationMethod.AddReward:
                return currentScore + reward + recurringBonusPerAnswer;

            case ScoreCalculationMethod.AddCurrentScore:
                return currentScore
                    + currentScore * reward / 100
                    + recurringBonusPerAnswer;

            case ScoreCalculationMethod.AddRewardEveryAnswer:
                // 登録した問題では継続報酬だけを加算
                return currentScore + recurringBonusPerAnswer;

            default:
                return currentScore + reward + recurringBonusPerAnswer;
        }
    }
}
