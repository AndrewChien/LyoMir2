namespace Robot.ProtocolAdapter;

public readonly record struct ProtocolWireMessage(
    int Ident,
    int Recog,
    int Param,
    int Tag,
    int Series,
    string Payload);
