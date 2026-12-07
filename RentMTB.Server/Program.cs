namespace RentMTB.Server;
internal static class Program {
 [STAThread] static void Main() { ApplicationConfiguration.Initialize(); Application.Run(new GUI.ServerForm()); }
}
