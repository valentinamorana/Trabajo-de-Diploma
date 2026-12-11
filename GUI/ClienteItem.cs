namespace GUI
{
    internal sealed class ClienteItem
    {
        public BE.Cliente Cliente { get; }
        public ClienteItem(BE.Cliente c) => Cliente = c;
        public override string ToString() => $"{Cliente.NombreCompleto} (DNI {Cliente.DNI})";
    }
}
