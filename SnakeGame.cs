using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace SnakeGame
{
    public partial class SnakeGame : Form
    {
        private const int CELL_SIZE_PIXELS = 30;                                                                             // Размер клетки игрового поля, в пикселях
        private const int ROWS_NUMBER = 15;                                                                                  // Количество рядов в игровом поле
        private const int COLS_NUMBER = 15;                                                                                 // Количество столбцов в игровом поле
        private const int FIELD_LEFT_OFFSET_PIXELS = 40;                                                                     // Отступ в пикселях от левого края формы
        private const int FIELD_TOP_OFFSET_PIXELS = 15;                                                                      // Отступ в пикселях от правого края формы
        private const int INITIAL_SNAKE_SPEED_INTERVAL = 300;                                                                  // Задержка (свойство "Interval") для основного игрового таймера TimerGameLoop
        private const int SPEED_INCREMENT_BY = 5;                                                                              // На сколько миллисекунд увеличить скорость "Змейки" при очередном поглощении змейкой "Еды"

        private enum SnakeDirection
        {
            Left,
            Right,
            Up,
            Down
        }

        private SnakeDirection snakeDirection = SnakeDirection.Up;                                                                // Текущее направление движения "Змейки"
        private LinkedList<Point> snake = new LinkedList<Point>();                                                                  // Список точек, содержащих координаты всего "тела Змейки"
        private Point food;                                                                                                           // Точка, содержащая координаты "Еды" для "Змейки"
        private Random rand = new Random();                                                                                            // Генератор псевдослучайных чисел. нужен для генерации очередной "Еды" в произвольном месте игрового поля
        private List<Point> obstacles = new List<Point>();                                                                           // Список препятствий
        private bool isGameEnded;                                                                                                       // Признак: игра завершена?

        private bool isGamePaused;
        private int foodAlpha = 255;
        private int foodAlphaInc = -25;
        private Stopwatch keyPressSensivityStopwatch = new Stopwatch();
        private int points = 0;
        private int foodEaten = 0;

        public SnakeGame()
        {
            InitializeComponent();
        }
        private void InitializeSnake()
        {
            snakeDirection = SnakeDirection.Up;
            snake.Clear();
            snake.AddFirst(new Point(ROWS_NUMBER - 1, COLS_NUMBER / 2 - 1));
        }
        public SnakeGame(List<Point> obstacles)
        {
            this.obstacles = obstacles;
        }
        private void SnakeGame_Load(object sender, EventArgs e)
        {
            DoubleBuffered = true;
            BackColor = Color.Black;
            StartGame();
        }
        private void StartGame()
        {
            // Инициализируем препятствия (стенка в центре)
            obstacles = new List<Point>
            {
                new Point(7, 5), new Point(7, 6), new Point(7, 7),
                new Point(7, 8), new Point(7, 9)
            };
            GenerateFood();     
            InitializeSnake();  
            isGameEnded = false;
            isGamePaused = false;
            foodAlpha = 255;
            foodAlphaInc = -25;
            points = 0;
            foodEaten = 0;
            TimerGameLoop.Start();
            TimerFoodBlink.Start();
            TimerGameLoop.Interval = INITIAL_SNAKE_SPEED_INTERVAL;
        }
        private void GenerateFood()
        {
            bool isClash;
            do
            {
                food = new Point(rand.Next(0, ROWS_NUMBER), rand.Next(0, COLS_NUMBER));
                // Проверяем, не попала ли еда на змейку или на препятствие
                isClash = snake.Any(p => p.X == food.X && p.Y == food.Y) ||
                          obstacles.Any(p => p.X == food.X && p.Y == food.Y);
            }
            while (isClash);
                // Ограничим минимальную задержку, чтобы игра не стала бесконечно быстрой
                if (TimerGameLoop.Interval > 50)
                    TimerGameLoop.Interval -= SPEED_INCREMENT_BY;
            
            foodAlpha = 255;
            foodAlphaInc = -25;

        }              
        private void SnakeGame_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            DrawGrid(g);
            DrawFood(g);
            DrawObstacles(g);
            DrawSnake(g);
            DrawStatsAndKeyboardHints(g);
        }
        private void DrawGrid(Graphics g)
        {
            for (int row = 0; row <= ROWS_NUMBER; row++)
            {
                g.DrawLine(Pens.Cyan,
                    new Point(FIELD_LEFT_OFFSET_PIXELS, FIELD_TOP_OFFSET_PIXELS + row * CELL_SIZE_PIXELS),
                    new Point(FIELD_LEFT_OFFSET_PIXELS + CELL_SIZE_PIXELS * ROWS_NUMBER, FIELD_TOP_OFFSET_PIXELS + row * CELL_SIZE_PIXELS)
                );

                for (int col = 0; col <= COLS_NUMBER; col++)
                {
                    g.DrawLine(Pens.Cyan,
                        new Point(FIELD_LEFT_OFFSET_PIXELS + col * CELL_SIZE_PIXELS, FIELD_TOP_OFFSET_PIXELS),
                        new Point(FIELD_LEFT_OFFSET_PIXELS + col * CELL_SIZE_PIXELS, FIELD_TOP_OFFSET_PIXELS + CELL_SIZE_PIXELS * COLS_NUMBER)
                    );
                }
            }
        }
        private void DrawObstacles(Graphics g)
        {
            if (obstacles == null) return;

            foreach (Point p in obstacles)
            {
                // Рисуем препятствия 
                g.FillRectangle(Brushes.Gray, new Rectangle(
                    FIELD_LEFT_OFFSET_PIXELS + p.Y * CELL_SIZE_PIXELS + 1,
                    FIELD_TOP_OFFSET_PIXELS + p.X * CELL_SIZE_PIXELS + 1,
                    CELL_SIZE_PIXELS - 1,
                    CELL_SIZE_PIXELS - 1));
            }
        }
        private void TimerGameLoop_Tick(object sender, EventArgs e)
        {
            if (IsGameOver())
            {
                GameOver();
            }
            else
            {
                MoveSnake();
                Invalidate();
            }
        }
        private void DrawSnake(Graphics g)
        {
            foreach (Point p in snake)
            {
                g.FillRectangle(Brushes.Lime, new Rectangle(
                    FIELD_LEFT_OFFSET_PIXELS + p.Y * CELL_SIZE_PIXELS + 1,
                    FIELD_TOP_OFFSET_PIXELS + p.X * CELL_SIZE_PIXELS + 1,
                    CELL_SIZE_PIXELS - 1,
                    CELL_SIZE_PIXELS - 1));
            }
        }
        private void DrawFood(Graphics g)
        {
            Rectangle foodRectangle = new Rectangle(
                FIELD_LEFT_OFFSET_PIXELS + food.Y * CELL_SIZE_PIXELS + 1,
                FIELD_TOP_OFFSET_PIXELS + food.X * CELL_SIZE_PIXELS + 1,
                CELL_SIZE_PIXELS - 1,
                CELL_SIZE_PIXELS - 1);
            Brush brushFood = new LinearGradientBrush(foodRectangle,
                Color.FromArgb(foodAlpha, Color.Crimson.R, Color.Crimson.G, Color.Crimson.B),
                Color.FromArgb(foodAlpha, Color.RosyBrown.R, Color.RosyBrown.G, Color.RosyBrown.B),
                100, true);
            g.FillEllipse(brushFood, foodRectangle);
            Brush brushFoodBorder = new SolidBrush(Color.FromArgb(foodAlpha, Color.Red.R, Color.Red.G, Color.Red.B));
            Pen penFoodBorder = new Pen(brushFoodBorder);
            g.DrawEllipse(penFoodBorder, foodRectangle);
            brushFood.Dispose();
            penFoodBorder.Dispose();
            brushFoodBorder.Dispose();
        }
        private void GameOver()
        {
            isGameEnded = true;
            TimerGameLoop.Stop();
            TimerFoodBlink.Stop();
            if (MessageBox.Show("Конец игры! Начать заново?", "Конец игры", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                StartGame();
            }

        }
        private void MoveSnake()
        {
            LinkedListNode<Point> head = snake.First;
            Point newHead = new Point(0, 0);

            switch (snakeDirection)
            {
                case SnakeDirection.Left: newHead = new Point(head.Value.X, head.Value.Y - 1); break;
                case SnakeDirection.Right: newHead = new Point(head.Value.X, head.Value.Y + 1); break;
                case SnakeDirection.Down: newHead = new Point(head.Value.X + 1, head.Value.Y); break;
                case SnakeDirection.Up: newHead = new Point(head.Value.X - 1, head.Value.Y); break;
            }

            // Проверка на выход за границы поля
            if (newHead.X < 0 || newHead.X >= ROWS_NUMBER || newHead.Y < 0 || newHead.Y >= COLS_NUMBER)
            {
                GameOver();
                return;
            }

            // Проверка на столкновение с самим собой
            if (snake.Any(p => p.X == newHead.X && p.Y == newHead.Y))
            {
                GameOver();
                return;
            }

            // Проверка на столкнговение с препятсвием
            if (obstacles.Any(p => p.X == newHead.X && p.Y == newHead.Y))
            {
                GameOver();
                return;
            }

            
            snake.AddFirst(newHead);

            if (newHead.X == food.X && newHead.Y == food.Y)
            {
                // съели еду, вознаграждаем игрока очками
                AddPlayerPoints();

                // увеличиваем счётчик съеденной еды
                foodEaten++;
            }

                if (newHead.X == food.X && newHead.Y == food.Y)
            {
                GenerateFood();
            }
            else
            {
                snake.RemoveLast();
            }

            Invalidate(); 
        }
        private bool IsGameOver()
        {
            LinkedListNode<Point> head = snake.First;
            switch (snakeDirection)
            {
                case SnakeDirection.Left:
                    return head.Value.Y - 1 < 0;
                case SnakeDirection.Right:
                    return head.Value.Y + 1 >= COLS_NUMBER;
                case SnakeDirection.Down:
                    return head.Value.X + 1 >= ROWS_NUMBER;
                case SnakeDirection.Up:
                    return head.Value.X - 1 < 0;
            }
            return false;
        }
        private void ChangeSnakeDirection(SnakeDirection restrictedDirection, SnakeDirection newDirection)
        {
            if (snakeDirection != restrictedDirection)
            {
                snakeDirection = newDirection;
            }
        }
        private void SnakeGame_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Left:
                case Keys.A:
                    ChangeSnakeDirection(SnakeDirection.Right, SnakeDirection.Left);
                    break;
                case Keys.Right:
                case Keys.D:
                    ChangeSnakeDirection(SnakeDirection.Left, SnakeDirection.Right);
                    break;
                case Keys.Down:
                case Keys.S:
                    ChangeSnakeDirection(SnakeDirection.Up, SnakeDirection.Down);
                    break;
                case Keys.Up:
                case Keys.W:
                    ChangeSnakeDirection(SnakeDirection.Down, SnakeDirection.Up);
                    break;
                case Keys.Escape:
                    TimerGameLoop.Stop();
                    TimerFoodBlink.Stop();
                    Close();
                    break;
                case Keys.Space:
                    if (isGameEnded && !TimerGameLoop.Enabled)
                    {
                    StartGame();
                    }
                else
                    {
                    PauseOrUnpauseGame();
                    }
                break;
            }
        }
        private void DrawStatsAndKeyboardHints(Graphics g)
        {
            Font fontStats = new Font("Consolas", 14);
            int statsLeftOffset = FIELD_LEFT_OFFSET_PIXELS + CELL_SIZE_PIXELS * COLS_NUMBER + 10;
            g.DrawString(string.Format("Длина змейки: {0}", snake.Count), fontStats, Brushes.Lime, new Point(statsLeftOffset, 10));
            g.DrawString(string.Format("Скорость: {0}", INITIAL_SNAKE_SPEED_INTERVAL - TimerGameLoop.Interval + 5), fontStats, Brushes.Lime, new Point(statsLeftOffset, 30));
            g.DrawString(string.Format("Очки: {0}", points), fontStats, Brushes.Goldenrod, new Point(statsLeftOffset, 50));
            g.DrawString(string.Format("Еды съедено: {0}", foodEaten), fontStats, Brushes.Crimson, new Point(statsLeftOffset, 70));

            g.DrawString("Управление:", fontStats, Brushes.White, new Point(statsLeftOffset, 160));
            g.DrawString("Вверх: ↑ или W", fontStats, Brushes.White, new Point(statsLeftOffset, 190));
            g.DrawString("Вниз:  ↓ или S", fontStats, Brushes.White, new Point(statsLeftOffset, 210));
            g.DrawString("Влево: ← или A", fontStats, Brushes.White, new Point(statsLeftOffset, 230));
            g.DrawString("Влево: → или D", fontStats, Brushes.White, new Point(statsLeftOffset, 250));
            g.DrawString("Пауза: [Space]", fontStats, Brushes.White, new Point(statsLeftOffset, 270));
            g.DrawString("Старт: [Space]", fontStats, Brushes.White, new Point(statsLeftOffset, 290));
            g.DrawString("Выход: [Escape]", fontStats, Brushes.White, new Point(statsLeftOffset, 310));

            if (isGamePaused)
            {
                g.DrawString("Игра на паузе...", fontStats, Brushes.Yellow, new Point(statsLeftOffset, 350));
            }
            fontStats.Dispose();
        }
        private void AddPlayerPoints()
        {
            if (food.X == 0 && food.Y == 0 || food.X == ROWS_NUMBER - 1 && food.Y == 0 || food.X == ROWS_NUMBER - 1 && food.Y == COLS_NUMBER - 1 || food.X == 0 && food.Y == COLS_NUMBER - 1)
            {
                points += 100;
            }
            else if (food.X == 0 || food.X == ROWS_NUMBER - 1 || food.Y == 0 || food.Y == COLS_NUMBER - 1)
            {
                points += 50;
            }
            else
            {
                points += 25;
            }
        }
        private void TimerFoodBlink_Tick(object sender, EventArgs e)
        {
            if (foodAlpha + 25 > 255)
            {
                foodAlphaInc = -25;
            }
            else if (foodAlpha - 25 < 0)
            {
                foodAlphaInc = 25;
            }
            foodAlpha += foodAlphaInc;
            Invalidate();
        }
        private void PauseOrUnpauseGame()
        {
            if (!isGamePaused)
            {
                TimerGameLoop.Stop();
                TimerFoodBlink.Stop();
                Invalidate();
            }
            else
            {
                TimerGameLoop.Start();
                TimerFoodBlink.Start();
            }
            isGamePaused = !isGamePaused;
        }
    }
}
