using UnityEngine;

/// מחזיק מידע בסיסי על כלי: סוג (רגלי/רץ/צריח/...) וצבע (לבן/שחור).
/// PieceMovement קורא ממנו את type+color כדי לבדוק חוקיות מהלך ותפיסות.
public class PieceBehaviour : MonoBehaviour
{
    [Header("Piece Identity")]
    public PieceType type;     // Pawn, Knight, Bishop, Rook, Queen, King
    public PieceColor color;   // White or Black

    // אופציונלי: שמירה אוטומטית של שם האובייקט לפי סוג/צבע (נחמד לדיבוג)
#if UNITY_EDITOR
    void OnValidate()
    {
        if (string.IsNullOrEmpty(gameObject.name))
            return;

        // אם שם האובייקט לא מתאר את הכלי, נעדכן בעדינות (אפשר למחוק אם לא רוצים)
        string wanted = $"{color}_{type}";
        // לא נדרוס אם כבר יש תוספות בשם (כמו _01), רק אם השם הוא ברירת מחדל/דומה
        if (!gameObject.name.StartsWith(wanted))
        {
            // השאר סיומת אם קיימת (למשל _01)
            string suffix = "";
            int us = gameObject.name.IndexOf('_', wanted.Length);
            if (us >= 0) suffix = gameObject.name.Substring(us);
            gameObject.name = wanted + suffix;
        }
    }
#endif
}
