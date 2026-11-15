/// <summary>
/// Що знаходиться в клітинці сітки.
/// </summary>
public enum CellType
{
    Empty,      // вільно, можна ходити
    Wall,       // незламна стіна
    Breakable,  // блок, який руйнується вибухом
    Bomb        // стоїть бомба
}
