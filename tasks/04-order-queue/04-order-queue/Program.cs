class Program
{
    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        
        var pendingOrderIds = new List<int>() { };

        int index = 1;
        
        while (index == 1)
        {
            Console.Clear();
            Console.WriteLine("Привет! Это твой менеджер заказов:)\n");
            
            Console.WriteLine("\tЧто вы хотите сделать:" +
                              "\n\t1. Добавить заказ" +
                              "\n\t2. Отменить заказ" +
                              "\n\t3. Посмотреть список заказов" +
                              "\n\t0. Выход");
            var amount = Console.ReadLine();
        
        
            switch (amount)
            {
                case "1":
                    ADD_ORDER(pendingOrderIds);
                    break;
                case "2":
                    REMOVE_ORDER(pendingOrderIds);
                    break;
                case "3":
                    CHECK_ORDER(pendingOrderIds);
                    break;
                case "0":
                    return;
                default:
                    Console.WriteLine("\nНеизвестный пункт меню");
                    break;
            }
            Console.WriteLine("\nНажми Enter, чтобы вернуться в меню.");
            Console.ReadLine();
        }
    }

    static void ADD_ORDER(List<int> pendingOrderIds)
    {
        Console.Clear();
        Console.WriteLine("Впиши номер заказа: ");
        
        var input = Console.ReadLine();

        if (int.TryParse(input, out int orderid))
        {
            pendingOrderIds.Add(orderid);
        }
        else
        {
            Console.WriteLine("Введи цельный номер заказа: ");
        }
    }

    static void REMOVE_ORDER(List<int> pendingOrderIds)
    {
        Console.Clear();

        CHECK_ORDER(pendingOrderIds);
        
        Console.WriteLine("\nВпиши номер заказа: ");
        
        var input = Console.ReadLine();

        if (int.TryParse(input, out int orderid))
        {
            if (pendingOrderIds.Remove(orderid))
            {
                Console.WriteLine($"Заказ {orderid} отменен!");
            }
            else
            {
                Console.WriteLine("Заказ не найден.");
            }
        }
        else
        {
            Console.WriteLine("Введи цельный номер заказа: ");
        }
    }

    static void CHECK_ORDER(List<int> pendingOrderIds)
    {
        if (pendingOrderIds.Count > 0)
        {
            Console.WriteLine("Все заказы:\t");
            foreach (var amount in pendingOrderIds)
            {
                Console.Write($"{amount}, \n");
            }
        
            Console.WriteLine($"\nВсего заказов: { pendingOrderIds.Count }");
        }
        else { Console.WriteLine("Нет ожидающих заказов");}
        
    }
}