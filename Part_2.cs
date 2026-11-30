//public class Employee
//{
//    public string Name { get; set; }
//}
//
//public class Manager
//{
//    public string Name { get; set; }
//}

// ---------------------------------------------------- SOLUTION --------------------------------------------- //

using System;

interface INamed
{
    string Name { get; set; }
}

class Employee : INamed
{
    public string Name { get; set; }
}

class Manager : INamed
{
    public string Name { get; set; }
}

class NamePrinter
{
    public void PrintName(INamed input)
        => Console.WriteLine(input.Name);
}