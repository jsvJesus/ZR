using ZoneReborn.World.Assets;
using ZoneReborn.World.Items;

namespace Server
{
    internal static class Program
    {
        private static int Main()
        {
            Console.WriteLine("Server starting...");

            try
            {
                AssetPaths assets =
                    AssetPaths.FromApplication();

                ItemDatabase database =
                    ItemDatabase.Read(assets);

                Console.WriteLine(
                    $"Item Database: {database.Count} items loaded.");

                foreach (ItemClass itemClass in
                         Enum.GetValues<ItemClass>())
                {
                    int count =
                        database.FindClass(itemClass).Count;

                    Console.WriteLine(
                        $"{itemClass}: {count}");
                }

                foreach (string warning in database.Warnings)
                {
                    Console.WriteLine(
                        $"[Warning] {warning}");
                }

                Console.WriteLine(
                    "Item Database initialized successfully.");

                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(
                    $"[Error] {exception}");

                return 1;
            }
        }
    }
}
