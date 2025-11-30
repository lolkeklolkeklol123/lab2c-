using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
public enum ItemType { Weapon, Armor, Potion, Quest }
public enum EquipSlot { Head, Body, Legs, RightHand, LeftHand, BothHands, None }
public interface IItem
{
    Guid Id { get; }
    string Name { get; }
    string Description { get; }
    ItemType Type { get; }
    int Weight { get; }
}
public interface IUse
{
    bool Use(Plr p, Inv inv);
}

public interface IEq
{
    EquipSlot Slot { get; }
    ES GetStats();
}

public interface IUpg
{
    IItem Upgrade(int lv);
}
public class ES
{
    public int Attack { get; set; }
    public int Defense { get; set; }
    public ES() { Attack = 0; Defense = 0; }
}
public abstract class ItB : IItem
{
    public Guid Id { get; private set; }
    public ItB() { Id = Guid.NewGuid(); }
    public virtual string Name { get; protected set; }
    public virtual string Description { get { return Name; } }
    public abstract ItemType Type { get; }
    public virtual int Weight { get; protected set; }
    public override string ToString() { return Name + " (" + Type.ToString() + ")"; }
}
public class Wpn : ItB, IEq, IUpg
{
    public override string Name { get; protected set; }
    public int Damage { get; private set; }
    public EquipSlot Slot { get; private set; }
    public override ItemType Type { get { return ItemType.Weapon; } }
    public Wpn(string n, int d, int w)
    {
        Name = n;
        Damage = d;
        Slot = EquipSlot.RightHand;
        Weight = w;
    }
    public ES GetStats()
    {
        ES s = new ES();
        s.Attack = Damage;
        return s;
    }
    public IItem Upgrade(int lv)
    {
        int inc = lv * Math.Max(1, Damage / 5 + 1);
        return new Wpn(Name + "+" + lv.ToString(), Damage + inc, Math.Max(1, Weight));
    }
}
public class Arm : ItB, IEq, IUpg
{
    public override string Name { get; protected set; }
    public int Defense { get; private set; }
    public EquipSlot Slot { get; private set; }
    public override ItemType Type { get { return ItemType.Armor; } }

    public Arm(string n, int def, EquipSlot sl, int w)
    {
        Name = n;
        Defense = def;
        Slot = sl;
        Weight = w;
    }
    public ES GetStats()
    {
        ES s = new ES();
        s.Defense = Defense;
        return s;
    }

    public IItem Upgrade(int lv)
    {
        int inc = lv * Math.Max(1, Defense / 4 + 1);
        return new Arm(Name + "+" + lv.ToString(), Defense + inc, Slot, Weight);
    }
}
public class Pot : ItB, IUse
{
    public override string Name { get; protected set; }
    public int HealAmount { get; private set; }
    public override ItemType Type { get { return ItemType.Potion; } }
    public Pot(string n, int heal, int w)
    {
        Name = n;
        HealAmount = heal;
        Weight = w;
    }
    public bool Use(Plr p, Inv inv)
    {
        p.Heal(HealAmount);
        return true;
    }
}
public class QI : ItB
{
    public override string Name { get; protected set; }
    public override ItemType Type { get { return ItemType.Quest; } }

    public QI(string n, int w)
    {
        Name = n;
        Weight = w;
    }
}
public interface IInv
{
    IReadOnlyList<IItem> Items { get; }
    int MaxWeight { get; }
    int CurrentWeight { get; }
    bool Add(IItem item);
    bool Remove(Guid itemId);
    IItem Find(Guid id);
    IEnumerable<T> FindAllOfType<T>() where T : class, IItem;
    string Display();
}
public class Inv : IInv
{
    private readonly List<IItem> _i = new List<IItem>();
    public IReadOnlyList<IItem> Items { get { return _i.AsReadOnly(); } }
    public int MaxWeight { get; private set; }
    public Inv(int mw) { MaxWeight = mw; }
    public int CurrentWeight
    {
        get
        {
            int s = 0;
            foreach (IItem it in _i) s += it.Weight;
            return s;
        }
    }
    public bool Add(IItem it)
    {
        if (it == null) return false;
        if (CurrentWeight + it.Weight > MaxWeight) return false;
        _i.Add(it);
        return true;
    }
    public bool Remove(Guid id)
    {
        IItem f = null;
        foreach (IItem it in _i)
        {
            if (it.Id == id) { f = it; break; }
        }
        if (f == null) return false;
        _i.Remove(f);
        return true;
    }
    public IItem Find(Guid id)
    {
        foreach (IItem it in _i) if (it.Id == id) return it;
        return null;
    }
    public IEnumerable<T> FindAllOfType<T>() where T : class, IItem
    {
        List<T> r = new List<T>();
        foreach (IItem it in _i)
        {
            T c = it as T;
            if (c != null) r.Add(c);
        }
        return r;
    }
    public string Display()
    {
        List<string> l = new List<string>();
        l.Add(string.Format("Инвентарь ({0}/{1} вес):", CurrentWeight, MaxWeight));
        if (_i.Count == 0) l.Add("  <пусто>");
        else
        {
            foreach (IItem it in _i)
            {
                string ex = "";
                Wpn w = it as Wpn;
                if (w != null) ex = " урон:" + w.Damage.ToString();
                Arm a = it as Arm;
                if (a != null) ex = " защ:" + a.GetStats().Defense.ToString() + " слот:" + a.Slot.ToString();
                Pot p = it as Pot;
                if (p != null) ex = " лечение:" + p.HealAmount.ToString();
                l.Add("  - [" + it.Id.ToString() + "] " + it.Name + " (" + it.Type.ToString() + ")" + ex + " в:" + it.Weight.ToString());
            }
        }
        return string.Join(Environment.NewLine, l.ToArray());
    }
}
public interface ICmb
{
    IItem Combine(IItem a, IItem b);
}
public class Cmb : ICmb
{
    private Dictionary<string, Func<IItem, IItem, IItem>> _r = new Dictionary<string, Func<IItem, IItem, IItem>>();

    private string K(Type t1, Type t2)
    {
        return t1.FullName + "|" + t2.FullName;
    }
    public void RegisterRecipe<T1, T2>(Func<IItem, IItem, IItem> recipe) where T1 : IItem where T2 : IItem
    {
        Type tt1 = typeof(T1);
        Type tt2 = typeof(T2);
        string k1 = K(tt1, tt2);
        string k2 = K(tt2, tt1);
        _r[k1] = recipe;
        _r[k2] = delegate(IItem b, IItem a) { return recipe(a, b); };
    }

    public IItem Combine(IItem a, IItem b)
    {
        if (a == null || b == null) return null;
        string k = K(a.GetType(), b.GetType());
        if (_r.ContainsKey(k))
        {
            try { return _r[k](a, b); } catch { return null; }
        }
        Wpn wa = a as Wpn;
        Wpn wb = b as Wpn;
        if (wa != null && wb != null)
        {
            return new Wpn(wa.Name + "-" + wb.Name + " (слито)", wa.Damage + wb.Damage, wa.Weight + wb.Weight);
        }

        return null;
    }
}
public interface IUpgSvc
{
    IItem Upgrade(IItem item, int levels);
}
public class UpgSvc : IUpgSvc
{
    public IItem Upgrade(IItem it, int lv)
    {
        IUpg up = it as IUpg;
        if (up != null) return up.Upgrade(lv);
        return it;
    }
}
public class Plr
{
    public string Name { get; private set; }
    public int MaxHp { get; private set; }
    public int Hp { get; private set; }
    public int BaseAttack { get; private set; }
    public int BaseDefense { get; private set; }
    private Dictionary<EquipSlot, IEq> _eq = new Dictionary<EquipSlot, IEq>();
    public Plr(string name)
    {
        Name = name;
        MaxHp = 100;
        Hp = 100;
        BaseAttack = 5;
        BaseDefense = 0;
    }
    public int Attack
    {
        get
        {
            int a = BaseAttack;
            foreach (var v in _eq.Values) a += v.GetStats().Attack;
            return a;
        }
    }
    public int Defense
    {
        get
        {
            int d = BaseDefense;
            foreach (var v in _eq.Values) d += v.GetStats().Defense;
            return d;
        }
    }
    public bool Equip(IEq item, Inv inv)
    {
        if (item == null) return false;
        EquipSlot slot = item.Slot;
        if (_eq.ContainsKey(slot))
        {
            _eq[slot] = item;
            return true;
        }
        _eq[slot] = item;
        return true;
    }
    public bool Unequip(EquipSlot slot, Inv inv)
    {
        if (!_eq.ContainsKey(slot)) return false;
        IEq it = _eq[slot];
        _eq.Remove(slot);
        IItem asItem = it as IItem;
        if (asItem != null)
        {
            if (!inv.Add(asItem))
            {
                _eq[slot] = it;
                return false;
            }
        }
        return true;
    }
    public void Heal(int amount)
    {
        Hp = Math.Min(MaxHp, Hp + amount);
    }

    public void Damage(int amount)
    {
        Hp = Math.Max(0, Hp - amount);
    }
    public string DisplayStatus()
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine(Name + ": HP " + Hp.ToString() + "/" + MaxHp.ToString() + "  Атк " + Attack.ToString() + "  Защ " + Defense.ToString());
        sb.AppendLine("Экипировка:");
        if (_eq.Count == 0) sb.AppendLine("  <нет>");
        else
        {
            foreach (var kv in _eq)
            {
                IItem maybe = kv.Value as IItem;
                string nm = "";
                if (maybe != null) nm = maybe.Name;
                sb.AppendLine("  " + kv.Key.ToString() + ": " + kv.Value.GetType().Name + " " + nm);
            }
        }
        return sb.ToString();
    }
}
[AttributeUsage(AttributeTargets.Method)]
public class UnitTestAttribute : Attribute { }
public static class TestRunner
{
    public static void RunAll()
    {
        List<MethodInfo> methods = new List<MethodInfo>();
        Assembly asm = Assembly.GetExecutingAssembly();
        Type[] types = asm.GetTypes();
        foreach (Type t in types)
        {
            MethodInfo[] methodsOfType = t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            foreach (MethodInfo m in methodsOfType)
            {
                object[] attrs = m.GetCustomAttributes(typeof(UnitTestAttribute), false);
                if (attrs != null && attrs.Length > 0) methods.Add(m);
            }
        }
        int passed = 0, failed = 0;
        Console.WriteLine("Найдено " + methods.Count.ToString() + " тестов.");
        foreach (MethodInfo m in methods)
        {
            try
            {
                m.Invoke(null, null);
                Console.WriteLine("[OK] " + (m.DeclaringType != null ? (m.DeclaringType.Name + "." + m.Name) : m.Name));
                passed++;
            }
            catch (TargetInvocationException tie)
            {
                Console.WriteLine("[НЕ ОК] " + (m.DeclaringType != null ? (m.DeclaringType.Name + "." + m.Name) : m.Name) + " -> " + (tie.InnerException != null ? tie.InnerException.Message : tie.Message));
                failed++;
            }
            catch (Exception ex)
            {
                Console.WriteLine("[НЕ ОК] " + (m.DeclaringType != null ? (m.DeclaringType.Name + "." + m.Name) : m.Name) + " -> " + ex.Message);
                failed++;
            }
        }
        Console.WriteLine("Тесты завершены. Успешно: " + passed.ToString() + ", Провалено: " + failed.ToString());
        if (failed > 0) Environment.ExitCode = 1;
    }
    public static void AreEqual<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception("Проверка не прошла. Ожидалось: " + (expected != null ? expected.ToString() : "null") + ", Фактически: " + (actual != null ? actual.ToString() : "null") + ". " + message);
    }
    public static void IsTrue(bool cond, string message)
    {
        if (!cond) throw new Exception("Проверка не прошла. " + message);
    }
}
public static class BuiltInTests
{
    [UnitTest]
    public static void Test_AddAndDisplayInventory()
    {
        Inv inv = new Inv(10);
        Wpn w = new Wpn("Короткий меч", 7, 3);
        Pot p = new Pot("Малое зелье", 10, 1);
        TestRunner.IsTrue(inv.Add(w), "не удалось добавить оружие");
        TestRunner.IsTrue(inv.Add(p), "не удалось добавить зелье");
        TestRunner.AreEqual(4, inv.CurrentWeight, "сумма веса");
        string disp = inv.Display();
        TestRunner.IsTrue(disp.IndexOf("Короткий меч") >= 0, "дисплей содержит меч");
    }
    [UnitTest]
    public static void Test_UsePotion()
    {
        Plr player = new Plr("Тестер");
        player.Damage(30);
        Inv inv = new Inv(50);
        Pot potion = new Pot("Целительное зелье", 25, 1);
        inv.Add(potion);
        Pot anyPotion = inv.FindAllOfType<Pot>().FirstOrDefault();
        TestRunner.IsTrue(anyPotion != null, "зелье не найдено");
        IUse usable = anyPotion as IUse;
        TestRunner.IsTrue(usable != null, "не реализует IUsable");
        int before = player.Hp;
        bool consumed = usable.Use(player, inv);
        TestRunner.IsTrue(consumed, "зелье не было использовано");
        TestRunner.IsTrue(player.Hp > before, "игрок не исцелился");
    }
    [UnitTest]
    public static void Test_EquipWeapon_AffectsAttack()
    {
        Plr player = new Plr("Воин");
        Inv inv = new Inv(50);
        Wpn sword = new Wpn("Клинок", 12, 4);
        inv.Add(sword);
        bool eq = player.Equip(sword, inv);
        TestRunner.IsTrue(eq, "ошибка экипировки");
        TestRunner.IsTrue(player.Attack >= (12 + player.BaseAttack), "атака не увеличилась");
    }
    [UnitTest]
    public static void Test_CombineWeapons()
    {
        Cmb comb = new Cmb();
        Wpn a = new Wpn("A", 5, 2);
        Wpn b = new Wpn("B", 8, 3);
        IItem outItem = comb.Combine(a, b);
        TestRunner.IsTrue(outItem is Wpn, "результат не оружие");
        Wpn w = outItem as Wpn;
        TestRunner.AreEqual(13, w.Damage, "сумма урона");
    }
    [UnitTest]
    public static void Test_UpgradeWeapon()
    {
        UpgSvc u = new UpgSvc();
        Wpn sword = new Wpn("Меч", 10, 4);
        IItem up = u.Upgrade(sword, 2);
        TestRunner.IsTrue(up is Wpn, "апгрейд не вернул оружие");
        Wpn wu = up as Wpn;
        TestRunner.IsTrue(wu.Damage > sword.Damage, "урон не увеличился");
    }
}
public static class DemoApp
{
    public static void RunInteractive()
    {
        Plr player = new Plr("Герой");
        Inv inv = new Inv(50);
        Cmb comb = new Cmb();
        UpgSvc upgr = new UpgSvc();

        comb.RegisterRecipe<Pot, Pot>(delegate(IItem ia, IItem ib)
        {
            Pot pa = ia as Pot;
            Pot pb = ib as Pot;
            if (pa == null || pb == null) return null;
            return new Pot(pa.Name + "+" + pb.Name, pa.HealAmount + pb.HealAmount + 5, Math.Max(1, pa.Weight + pb.Weight - 1));
        });
        Wpn sword = new Wpn("Ржавый меч", 6, 5);
        Arm armor = new Arm("Кожаная броня", 3, EquipSlot.Body, 6);
        Pot potion = new Pot("Малое зелье", 15, 1);
        inv.Add(sword); inv.Add(armor); inv.Add(potion);

        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Демонстрация инвентаря ===");
            Console.WriteLine("1) Показать инвентарь");
            Console.WriteLine("2) Показать игрока");
            Console.WriteLine("3) Добавить демонстрационный предмет");
            Console.WriteLine("4) Использовать зелье по id");
            Console.WriteLine("5) Экипировать предмет по id");
            Console.WriteLine("6) Скомбинировать два предмета по id");
            Console.WriteLine("7) Улучшить предмет по id");
            Console.WriteLine("8) Запустить тесты");
            Console.WriteLine("0) Выйти");
            Console.Write("Выбор: ");
            string c = Console.ReadLine();
            if (string.IsNullOrEmpty(c)) continue;
            if (c == "0") break;
            try
            {
                if (c == "1")
                {
                    Console.WriteLine(inv.Display());
                }
                else if (c == "2")
                {
                    Console.WriteLine(player.DisplayStatus());
                }
                else if (c == "3")
                {
                    Console.WriteLine("Добавить: (w) Оружие, (a) Броня, (p) Зелье, (q) Квестовый предмет");
                    string t = Console.ReadLine();
                    if (t == "w") { inv.Add(new Wpn("Новый меч", 8, 4)); }
                    if (t == "a") { inv.Add(new Arm("Новая броня", 4, EquipSlot.Body, 5)); }
                    if (t == "p") { inv.Add(new Pot("Свежее зелье", 20, 1)); }
                    if (t == "q") { inv.Add(new QI("Странный реликт", 1)); }
                    Console.WriteLine("Добавлено.");
                }
                else if (c == "4")
                {
                    Console.Write("Введите id предмета: ");
                    Guid? id4 = ReadGuidOrNull();
                    if (id4 == null) continue;
                    IItem it4 = inv.Find(id4.Value);
                    if (it4 == null) { Console.WriteLine("Не найдено."); continue; }
                    IUse u = it4 as IUse;
                    if (u != null)
                    {
                        bool consumed = u.Use(player, inv);
                        if (consumed) inv.Remove(it4.Id);
                        Console.WriteLine("Использовано.");
                    }
                    else Console.WriteLine("Предмет не является используемым.");
                }
                else if (c == "5")
                {
                    Console.Write("Введите id предмета: ");
                    Guid? id5 = ReadGuidOrNull();
                    if (id5 == null) continue;
                    IItem it5 = inv.Find(id5.Value);
                    if (it5 == null) { Console.WriteLine("Не найдено."); continue; }
                    IEq eq = it5 as IEq;
                    if (eq != null)
                    {
                        bool ok = player.Equip(eq, inv);
                        if (ok) inv.Remove(it5.Id);
                        Console.WriteLine(ok ? "Экипировано." : "Не удалось экипировать.");
                    }
                    else Console.WriteLine("Предмет нельзя экипировать.");
                }
                else if (c == "6")
                {
                    Console.Write("Первый id: ");
                    Guid? id6a = ReadGuidOrNull();
                    Console.Write("Второй id: ");
                    Guid? id6b = ReadGuidOrNull();
                    if (id6a == null || id6b == null) continue;
                    IItem ia = inv.Find(id6a.Value);
                    IItem ib = inv.Find(id6b.Value);
                    if (ia == null || ib == null) { Console.WriteLine("Один из предметов не найден."); continue; }
                    IItem res = comb.Combine(ia, ib);
                    if (res == null) { Console.WriteLine("Нельзя комбинировать."); continue; }
                    inv.Remove(ia.Id); inv.Remove(ib.Id);
                    inv.Add(res);
                    Console.WriteLine("Комбинация -> " + res.Name);
                }
                else if (c == "7")
                {
                    Console.Write("id предмета: ");
                    Guid? id7 = ReadGuidOrNull();
                    if (id7 == null) continue;
                    IItem it7 = inv.Find(id7.Value);
                    if (it7 == null) { Console.WriteLine("Не найдено."); continue; }
                    IItem upgraded = upgr.Upgrade(it7, 1);
                    if (object.ReferenceEquals(upgraded, it7)) { Console.WriteLine("Нельзя улучшить."); continue; }
                    inv.Remove(it7.Id);
                    inv.Add(upgraded);
                    Console.WriteLine("Улучшено -> " + upgraded.Name);
                }
                else if (c == "8")
                {
                    TestRunner.RunAll();
                }
                else
                {
                    Console.WriteLine("Неизвестный выбор.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка: " + ex.Message);
            }
        }
    }
    private static Guid? ReadGuidOrNull()
    {
        string s = Console.ReadLine();
        Guid g;
        if (Guid.TryParse(s, out g)) return g;
        Console.WriteLine("Неверный GUID.");
        return null;
    }
}
class Program
{
    static void Main(string[] args)
    {
        if (args != null && args.Length > 0 && args[0] != null && args[0].ToLower() == "test")
        {
            TestRunner.RunAll();
            return;
        }
        DemoApp.RunInteractive();
    }
}
