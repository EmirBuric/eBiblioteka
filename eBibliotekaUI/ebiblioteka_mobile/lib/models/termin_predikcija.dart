import 'package:flutter/material.dart';
import 'package:json_annotation/json_annotation.dart';
import 'termin.dart';

part 'termin_predikcija.g.dart';

@JsonSerializable()
class TerminPredikcija {
  int terminId;
  int? citaonicaId;
  DateTime? datum;

  @TimeOfDayConverter()
  TimeOfDay? start;

  @TimeOfDayConverter()
  TimeOfDay? kraj;
  bool predvidjenaZauzetost;
  double vjerovatnocaZauzetosti;
  String nivoPotraznje;

  TerminPredikcija({
    this.terminId = 0,
    this.citaonicaId,
    this.datum,
    this.start,
    this.kraj,
    this.predvidjenaZauzetost = false,
    this.vjerovatnocaZauzetosti = 0.0,
    this.nivoPotraznje = 'Niska',
  });

  factory TerminPredikcija.fromJson(Map<String, dynamic> json) =>
      _$TerminPredikcijaFromJson(json);

  Map<String, dynamic> toJson() => _$TerminPredikcijaToJson(this);
}
