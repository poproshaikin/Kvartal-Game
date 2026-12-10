namespace Kvartal.Sim.Commands;

public interface ICommandHandler
{
    /// <summary>Changes the world as asked. Impossible or forbidden requests are ignored.</summary>
    void Handle(Command command);
}
