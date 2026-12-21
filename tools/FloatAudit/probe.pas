unit UserScript;
function Process(e: IInterface): integer;
var f: IInterface;
begin
  if Signature(e) = 'SMQN' then begin
    f := ElementByIndex(ElementByIndex(ElementByPath(e, 'Quests'), 0), 2);
    AddMessage('Reset ' + EditorID(e) + ' ' + SortKey(f, True));
  end;
  if Signature(e) = 'LIGH' then begin
    f := ElementByIndex(ElementBySignature(e,'DATA'),7);
    AddMessage('Period ' + EditorID(e) + ' ' + SortKey(ElementByIndex(f,0), True));
  end;
  if Signature(e) = 'MOVT' then begin
    AddMessage('Angle ' + EditorID(e) + ' ' + SortKey(ElementByIndex(ElementBySignature(e,'SPED'),8),True));
    AddMessage('Speed ' + EditorID(e) + ' ' + SortKey(ElementByIndex(ElementBySignature(e,'INAM'),0),True));
  end;
  if Signature(e) <> 'GLOB' then Exit;
  f := ElementBySignature(e, 'FLTV');
  AddMessage('DMP ' + EditorID(e) + ' ' + SortKey(f, True) + ' ' + GetEditValue(f));
end;
end.
