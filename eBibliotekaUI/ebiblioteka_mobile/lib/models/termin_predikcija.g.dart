// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'termin_predikcija.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

TerminPredikcija _$TerminPredikcijaFromJson(Map<String, dynamic> json) =>
    TerminPredikcija(
      terminId: (json['terminId'] as num?)?.toInt() ?? 0,
      citaonicaId: (json['citaonicaId'] as num?)?.toInt(),
      datum: json['datum'] == null
          ? null
          : DateTime.parse(json['datum'] as String),
      start: _$JsonConverterFromJson<String, TimeOfDay>(
          json['start'], const TimeOfDayConverter().fromJson),
      kraj: _$JsonConverterFromJson<String, TimeOfDay>(
          json['kraj'], const TimeOfDayConverter().fromJson),
      predvidjenaZauzetost: json['predvidjenaZauzetost'] as bool? ?? false,
      vjerovatnocaZauzetosti:
          (json['vjerovatnocaZauzetosti'] as num?)?.toDouble() ?? 0.0,
      nivoPotraznje: json['nivoPotraznje'] as String? ?? 'Niska',
    );

Map<String, dynamic> _$TerminPredikcijaToJson(TerminPredikcija instance) =>
    <String, dynamic>{
      'terminId': instance.terminId,
      'citaonicaId': instance.citaonicaId,
      'datum': instance.datum?.toIso8601String(),
      'start': _$JsonConverterToJson<String, TimeOfDay>(
          instance.start, const TimeOfDayConverter().toJson),
      'kraj': _$JsonConverterToJson<String, TimeOfDay>(
          instance.kraj, const TimeOfDayConverter().toJson),
      'predvidjenaZauzetost': instance.predvidjenaZauzetost,
      'vjerovatnocaZauzetosti': instance.vjerovatnocaZauzetosti,
      'nivoPotraznje': instance.nivoPotraznje,
    };

Value? _$JsonConverterFromJson<Json, Value>(
  Object? json,
  Value? Function(Json json) fromJson,
) =>
    json == null ? null : fromJson(json as Json);

Json? _$JsonConverterToJson<Json, Value>(
  Value? value,
  Json? Function(Value value) toJson,
) =>
    value == null ? null : toJson(value);
